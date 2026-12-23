import React, {useEffect, useState} from 'react';

// Free hosting puts an idle server to sleep, so explain a long first load
function Loading({children}) {
    const [slow, setSlow] = useState(false);

    useEffect(() => {
        const id = setTimeout(() => setSlow(true), 5000);
        return () => clearTimeout(id);
    }, []);

    return <p className="notice" role="status">{children}{slow && ' The server is waking up, this can take a minute or two.'}</p>;
}

export default Loading;
