using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using WikiGuesser.Server.Interfaces.Repositories;
using WikiGuesser.Server.Interfaces.Services;
using WikiGuesser.Server.Models;

namespace WikiGuesser.Server.Services;

public class WikipediaService : IWikipediaService
{
    private readonly HttpClient _httpClient;
    private readonly IWikipediaRepository _wikipediaRepository;
    private readonly ILogger<WikipediaService> _logger;

    public WikipediaService(HttpClient httpClient, IWikipediaRepository wikipediaRepository,
        ILogger<WikipediaService> logger)
    {
        _httpClient = httpClient;
        _wikipediaRepository = wikipediaRepository;
        _logger = logger;
    }
    

    public async Task<string> GetArticle(string title)
    {
        var url = $"https://en.wikipedia.org/api/rest_v1/page/html/{Uri.EscapeDataString(title)}";

        try
        {
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode) return await response.Content.ReadAsStringAsync();

            throw new Exception("Article not found.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching article from Wikipedia");
            throw;
        }
    }

    public async Task<string> GetRandomCity()
    {
        await EnsureCitiesAsync();
        return await _wikipediaRepository.GetRandomCityAsync();
    }

    private async Task EnsureCitiesAsync()
    {
        var countryCodes = new List<string>
        {
            "AF", "AL", "DZ", "AD", "AO", "AG", "AR", "AM", "AU", "AT", "AZ",
            "BS", "BH", "BD", "BB", "BY", "BE", "BZ", "BJ", "BT", "BO", "BA",
            "BW", "BR", "BN", "BG", "BF", "BI", "CV", "KH", "CM", "CA", "CF",
            "TD", "CL", "CN", "CO", "KM", "CD", "CR", "HR", "CU", "CY", "CZ",
            "DK", "DJ", "DM", "DO", "EC", "EG", "SV", "GQ", "ER", "EE", "SZ",
            "ET", "FJ", "FI", "FR", "GA", "GM", "GE", "DE", "GH", "GR", "GD",
            "GT", "GN", "GW", "GY", "HT", "HN", "HU", "IS", "IN", "ID", "IR",
            "IQ", "IE", "IL", "IT", "JM", "JP", "JO", "KZ", "KE", "KI", "KP",
            "KR", "KW", "KG", "LA", "LV", "LB", "LS", "LR", "LY", "LI", "LT",
            "LU", "MG", "MW", "MY", "MV", "ML", "MT", "MH", "MR", "MU", "MX",
            "FM", "MD", "MC", "MN", "ME", "MA", "MZ", "MM", "NA", "NR", "NP",
            "NL", "NZ", "NI", "NE", "NG", "MK", "NO", "OM", "PK", "PW", "PS",
            "PA", "PG", "PY", "PE", "PH", "PL", "PT", "QA", "RO", "RU", "RW",
            "KN", "LC", "VC", "WS", "SM", "ST", "SA", "SN", "RS", "SC", "SL",
            "SG", "SK", "SI", "SB", "SO", "ZA", "SS", "ES", "LK", "SD", "SR",
            "SE", "CH", "SY", "TJ", "TZ", "TH", "TL", "TG", "TO", "TT", "TN",
            "TR", "TM", "TV", "UG", "UA", "AE", "GB", "US", "UY", "UZ", "VU",
            "VE", "VN", "YE", "ZM", "ZW"
        };
        var cities = new List<string>();

        if (await _wikipediaRepository.IsCityTableEmpty())
            foreach (var code in countryCodes)
            {
                cities = await GetRandomCitiesFromCountry(code);
                if (cities.Count > 0)
                {
                    var country = new Country { Name = code };
                    await _wikipediaRepository.AddCountryAsync(country);

                    foreach (var city in cities)
                    {
                        var newCity = new City { Name = city, CountryId = country.Id };
                        await _wikipediaRepository.AddCityAsync(newCity);
                    }
                }
            }
    }

    public async Task<List<string>> GetRandomCitiesFromCountry(string country)
    {
        var url = $"http://api.geonames.org/searchJSON?country={country}&featureClass=P&maxRows=100&username=msiwy";

        try
        {
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                var cities = json["geonames"].Select(x => x["name"].ToString()).ToList();

                var random = new Random();
                return cities.OrderBy(x => random.Next()).Take(10).ToList();
            }

            return new List<string>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching random cities from country");
            return new List<string>();
        }
    }

    public async Task<Location> GetLocation(string city)
    {
        var url = $"http://api.geonames.org/searchJSON?q={Uri.EscapeDataString(city)}&maxRows=1&username=msiwy";

        try
        {
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                var locationData = json["geonames"].FirstOrDefault();

                if (locationData == null) throw new Exception("Location not found");

                return new Location
                {
                    Latitude = locationData["lat"].ToString(),
                    Longitude = locationData["lng"].ToString(),
                    CountryName = locationData["countryName"].ToString()
                };
            }

            throw new Exception("Location not found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching location data");
            throw;
        }
    }

    public async Task<string> GetCityDescription(string city)
    {
        var url = $"https://en.wikipedia.org/api/rest_v1/page/summary/{Uri.EscapeDataString(city)}";

        try
        {
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                if (json["type"]?.ToString() == "disambiguation") return "Strona nie została znaleziona.";
                return json["extract_html"].ToString();
            }

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return "Strona nie została znaleziona.";

            throw new Exception($"Wikipedia request failed. Status code: {response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching city description");
            throw;
        }
    }

    public async Task<WeatherData> GetWeather(string city)
    {
        var url = $"http://api.weatherapi.com/v1/current.json?key=214f2be23ac3438b9c7151949240512&q={Uri.EscapeDataString(city)}&aqi=no";

        try
        {
            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var jsonObject = JObject.Parse(content);
                var weatherData = new WeatherData
                {
                    Current = new Current
                    {
                        TempC = jsonObject["current"]["temp_c"].Value<double>().ToString(CultureInfo.InvariantCulture)
                    },
                    Location = new WeatherLocation
                    {
                        LocalTime = jsonObject["location"]["localtime"].ToString()
                    }
                };
                
                return weatherData;
            }

            throw new Exception($"Weather data not found. Status code: {response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching weather data");
            throw;
        }
    }

    public async Task<WikipediaArticle> GetRandomArticleAsync()
    {
        var article = await _wikipediaRepository.GetRandomCachedArticleAsync();
        for (var attempt = 0; article == null && attempt < 3; attempt++)
        {
            await CacheBatchAsync();
            article = await _wikipediaRepository.GetRandomCachedArticleAsync();
        }
        if (article == null) throw new Exception("No articles available");

        WeatherData? weather = null;
        try
        {
            weather = await GetWeather($"{article.Latitude},{article.Longitude}");
        }
        catch (Exception)
        {
            // Already logged; the game is playable without the weather
        }

        return new WikipediaArticle
        {
            ArticleName = article.ArticleName,
            Summary = article.Description,
            Location = new Location
            {
                Latitude = article.Latitude,
                Longitude = article.Longitude,
                CountryName = article.CountryName
            },
            Weather = weather?.Current.TempC,
            Timezone = weather?.Location.LocalTime
        };
    }

    private const int BatchSize = 20; // Wikipedia's limit for extracts in one request
    private static readonly SemaphoreSlim CacheLock = new(1, 1);

    // Text and coordinates come from the same article, so they always describe the same place
    private async Task CacheBatchAsync()
    {
        await CacheLock.WaitAsync();
        try
        {
            await EnsureCitiesAsync();
            var names = await _wikipediaRepository.GetRandomCitiesAsync(BatchSize);
            var cached = await _wikipediaRepository.GetCachedArticleNamesAsync();
            var json = JObject.Parse(await _httpClient.GetStringAsync(
                "https://en.wikipedia.org/w/api.php?action=query&format=json&formatversion=2&redirects=1" +
                "&prop=extracts|coordinates|pageprops&exintro=1&exlimit=max&colimit=max&coprop=type" +
                $"&ppprop=disambiguation&titles={Uri.EscapeDataString(string.Join('|', names))}"));

            foreach (var page in json["query"]?["pages"] ?? new JArray())
            {
                var coordinates = page["coordinates"]?.FirstOrDefault();
                var type = coordinates?["type"]?.ToString() ?? "";
                var summary = FirstParagraph(page["extract"]?.ToString() ?? "");
                if (coordinates == null || summary == null || page["pageprops"]?["disambiguation"] != null ||
                    !(type == "" || type.StartsWith("city") || type.StartsWith("adm"))) continue;

                // "Forest, Belgium" and "Union (town)" would give the answer away
                var name = Regex.Replace(page["title"]!.ToString(), @"\s*(,|\().*$", "");
                var latitude = coordinates["lat"]!.Value<double>().ToString(CultureInfo.InvariantCulture);
                var longitude = coordinates["lon"]!.Value<double>().ToString(CultureInfo.InvariantCulture);
                if (!cached.Add(name)) continue;

                var country = await GetCountryName(latitude, longitude);
                if (country == null || country == name) continue;

                await _wikipediaRepository.AddArticleToCacheAsync(new CachedArticle
                {
                    ArticleName = name,
                    // Also hides words made from the name, such as "Haitian"
                    Description = Regex.Replace(summary, $@"\b{Regex.Escape(country)}\w*", "COUNTRY"),
                    Latitude = latitude,
                    Longitude = longitude,
                    CountryName = country
                });
            }
        }
        finally
        {
            CacheLock.Release();
        }
    }

    private static string? FirstParagraph(string html)
    {
        return Regex.Matches(html, @"<p\b[^>]*>(.*?)</p>", RegexOptions.Singleline)
            .Select(m => CleanText(m.Groups[1].Value))
            .Where(text => text.Length >= 100)
            .Select(text => $"<p>{text}</p>")
            .FirstOrDefault();
    }

    // Extracts come with leftovers of removed audio and pronunciation templates, such as "( ; )"
    private static string CleanText(string html)
    {
        var text = Regex.Replace(html, @"<(?!/?(b|i)\b)[^>]*>", "");
        text = Regex.Replace(text, @"<(/?[bi])\b[^>]*>", "<$1>");
        text = Regex.Replace(text, @"<i>\s*</i>", "");
        text = Regex.Replace(text, @"\(\s*[;,:]\s*", "(");
        text = Regex.Replace(text, @"\s*\(\s*\)", "");
        text = Regex.Replace(text, @"\(\s+", "(");
        text = Regex.Replace(text, @"\s+([,;.)])", "$1");
        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    private async Task<string?> GetCountryName(string latitude, string longitude)
    {
        var json = JObject.Parse(await _httpClient.GetStringAsync(
            $"http://api.geonames.org/countryCodeJSON?lat={latitude}&lng={longitude}&radius=20&username=msiwy"));
        return json["countryName"]?.ToString();
    }

    public async Task PopulateCacheAsync(int count = 500, CancellationToken cancellationToken = default)
    {
        // The city list may be too small to ever reach the target, hence the limit on attempts
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var cached = await _wikipediaRepository.CountCachedArticlesAsync();
            if (cached >= count) return;
            _logger.LogInformation("Article cache: {Cached}/{Count}", cached, count);

            try
            {
                await CacheBatchAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to cache a batch of articles");
            }

            // Stay well below the Wikimedia and GeoNames rate limits
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
        }
    }

    private static readonly ConcurrentDictionary<string, DailyCityData> DailyCache = new();

    public async Task<DailyCityData> GetDailyCityData(string city)
    {
        var today = DateTime.UtcNow.Date;
        if (DailyCache.TryGetValue(city, out var known) && known.Date == today) return known;

        try
        {
            var summary = JObject.Parse(await _httpClient.GetStringAsync(
                $"https://en.wikipedia.org/api/rest_v1/page/summary/{Uri.EscapeDataString(city)}"));
            var description = summary["extract_html"]?.ToString() ?? "";
            var image = summary["thumbnail"]?["source"]?.ToString();

            var data = new DailyCityData
            {
                CityName = city,
                Description = description,
                Location = await GetLocation(city),
                Weather = await GetWeather(city),
                Population = await GetPopulationData(city),
                Landmarks = (await GetCityLandmarks(city)).Select(l => HideName(l, city)).ToList(),
                History = HideName(description, city),
                Photos = image == null ? new List<string>() : new List<string> { image },
                Date = today
            };
            if (LargeCities.Contains(city)) DailyCache[city] = data;
            return data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching daily city data for {CityName}", city);
            throw;
        }
    }

    private static string HideName(string text, string city) =>
        Regex.Replace(text, Regex.Escape(city), "CITY", RegexOptions.IgnoreCase);

    private async Task<string> GetPopulationData(string city)
    {
        var url = $"http://api.geonames.org/searchJSON?q={Uri.EscapeDataString(city)}&maxRows=1&username=msiwy&style=full";
        var response = await _httpClient.GetAsync(url);
        if (response.IsSuccessStatusCode) {
            var content = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(content);
            return json["geonames"]?.FirstOrDefault()?["population"]?.ToString() ?? "Unknown";
        }
        return "Population data unavailable";
    }
    
    private async Task<List<string>> GetCityLandmarks(string city)
    {
        var url = $"https://en.wikipedia.org/w/api.php?action=query&prop=links&titles={Uri.EscapeDataString(city)}&redirects=1&plnamespace=0&pllimit=500&format=json";
        var response = await _httpClient.GetAsync(url);
        
        if (response.IsSuccessStatusCode) {
            var content = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(content);
            var page = json["query"]["pages"].First.First;
            
            var landmarks = new List<string>();
            if (page["links"] != null) {
                foreach (var link in page["links"]) {
                    var title = link["title"].ToString();
                    if (title.Contains("Museum") || title.Contains("Palace") || 
                        title.Contains("Cathedral") || title.Contains("Monument")) {
                        landmarks.Add(title);
                    }
                }
            }
            return landmarks.Take(5).ToList();
        }
        return new List<string>() { "No landmarks found" };
    }
    
    private static readonly List<string> LargeCities = new List<string>
    {
        // North America
        "New York", "Los Angeles", "Chicago", "Houston", "Phoenix", "Philadelphia", "San Antonio", "San Diego", 
        "Dallas", "Toronto", "Montreal", "Vancouver", "Mexico City", "Guadalajara", "Monterrey",
        
        // South America
        "São Paulo", "Rio de Janeiro", "Brasília", "Salvador", "Buenos Aires", "Lima", "Bogotá", "Santiago", 
        "Caracas", "Quito", "Medellín", "Cali", "Montevideo", "La Paz", "Asunción",
        
        // Europe
        "London", "Berlin", "Madrid", "Rome", "Paris", "Vienna", "Amsterdam", "Barcelona", "Munich", "Milan",
        "Warsaw", "Prague", "Brussels", "Dublin", "Lisbon", "Stockholm", "Copenhagen", "Helsinki", "Oslo",
        "Athens", "Budapest", "Bucharest", "Sofia", "Belgrade", "Zagreb", "Kyiv", "Minsk", "Riga", "Vilnius",
        
        // Africa
        "Cairo", "Lagos", "Kinshasa", "Johannesburg", "Algiers", "Casablanca", "Nairobi", "Khartoum", "Addis Ababa",
        "Dar es Salaam", "Cape Town", "Tunis", "Rabat", "Accra", "Dakar", "Luanda", "Abidjan", "Maputo",
        
        // Asia
        "Tokyo", "Delhi", "Shanghai", "Mumbai", "Beijing", "Dhaka", "Istanbul", "Karachi", "Guangzhou", "Seoul",
        "Jakarta", "Bangkok", "Ho Chi Minh City", "Taipei", "Hong Kong", "Singapore", "Kuala Lumpur", "Manila",
        "Bangalore", "Chennai", "Kolkata", "Osaka", "Shenzhen", "Chengdu", "Lahore", "Hyderabad", "Riyadh",
        "Dubai", "Abu Dhabi", "Jeddah", "Tehran", "Baghdad", "Almaty", "Tashkent", "Hanoi", "Yangon", "Phnom Penh",
        
        // Oceania
        "Sydney", "Melbourne", "Brisbane", "Perth", "Auckland", "Wellington", "Christchurch", "Adelaide",
        
        // Additional Major Cities
        "Moscow", "Bangalore", "Ahmedabad", "Chongqing", "Wuhan", "Tianjin", "Xi'an", "Chengdu",
        "Nanjing", "Dongguan", "Hangzhou", "Shenyang", "Busan", "Incheon", "Fukuoka", "Sapporo", "Kyoto",
        "Casablanca", "Alexandria", "Ankara", "Izmir", "Damascus", "Kabul", "Kathmandu", "Colombo", "Pune",
        "Surat", "Jaipur", "Lucknow", "Kanpur", "Nagpur", "Indore", "Thane", "Bhopal", "Visakhapatnam",
        "Brussels", "Manchester", "Birmingham", "Glasgow", "Liverpool", "Lyon", "Marseille", "Lille", "Naples",
        "Turin", "Valencia", "Seville", "Zaragoza", "Frankfurt", "Düsseldorf", "Stuttgart", "Portland", "Denver",
        "Boston", "Detroit", "Seattle", "Minneapolis", "Austin", "San Jose", "Jacksonville", "Charlotte",
        "San Francisco", "Indianapolis", "Columbus", "Fort Worth", "Washington", "Nashville", "Memphis",
        "Baltimore", "Louisville", "Milwaukee", "Albuquerque", "Tucson", "Fresno", "Sacramento",
        "Guadalajara", "Monterrey", "Puebla", "Toluca", "León", "Tijuana", "Montreal", "Calgary", "Edmonton",
        "Ottawa", "Winnipeg", "Quebec City", "Hamilton", "Havana", "Osaka", "Nagoya", "Sapporo", "Kobe",
        "Kyoto", "Fukuoka", "Kawasaki", "Saitama", "Hiroshima", "Yekaterinburg", "Novosibirsk", "Samara"
    };
    
    public async Task<string> GetDailyCity()
    {
        var today = DateTime.UtcNow.Date - TimeSpan.FromDays(1);
        var seed = today.Year * 10000 + today.Month * 100 + today.Day;
        var random = new Random(seed);
        
        return LargeCities[random.Next(LargeCities.Count)];
    }
    
    
}