// Tells C# when someone comes back to the app, so it can fetch changes from other devices.
export function watchReturns(shell) {
    const check = () => { if (!document.hidden) shell.invokeMethodAsync('OnReturn'); };
    document.addEventListener('visibilitychange', check);
    window.addEventListener('online', check);
    return {
        stop: () => {
            document.removeEventListener('visibilitychange', check);
            window.removeEventListener('online', check);
        }
    };
}
