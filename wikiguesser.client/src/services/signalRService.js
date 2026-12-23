import {HubConnectionBuilder, LogLevel} from '@microsoft/signalr';

const createSignalRConnection = (hub, token) =>
    new HubConnectionBuilder()
        .withUrl(`${import.meta.env.VITE_API_URL}/${hub}`, {accessTokenFactory: () => token})
        .configureLogging(LogLevel.Warning)
        .withAutomaticReconnect({
            nextRetryDelayInMilliseconds: ({previousRetryCount}) => Math.min(1000 * 2 ** previousRetryCount, 10000)
        })
        .build();

export default createSignalRConnection;
