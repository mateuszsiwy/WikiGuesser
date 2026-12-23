import React from 'react';

// The server puts these words in place of the names it hides
export const redact = (html) =>
    html.replace(/\b(COUNTRY|CITY)\b/g, (word) => `<span class="redacted">${word.toLowerCase()}</span>`);

function Article({title, summary, weather, localTime}) {
    return (
        <article className="article">
            <h1>{title}</h1>
            <div dangerouslySetInnerHTML={{__html: redact(summary)}}/>
            {weather != null && (
                <dl>
                    <div><dt>Now</dt><dd>{weather} °C</dd></div>
                    <div><dt>Local time</dt><dd>{localTime?.split(' ')[1]}</dd></div>
                </dl>
            )}
        </article>
    );
}

export default Article;
