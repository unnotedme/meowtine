// Opens a small database inside the browser, and makes it on the first visit.
const database = new Promise((resolve, reject) => {
    const request = indexedDB.open('meowtine', 1);
    request.onupgradeneeded = () => request.result.createObjectStore('saves');
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
});

// Runs one read or write and waits until it has really finished.
async function run(mode, action) {
    const transaction = (await database).transaction('saves', mode);
    const request = action(transaction.objectStore('saves'));
    return new Promise((resolve, reject) => {
        transaction.oncomplete = () => resolve(request.result ?? null);
        transaction.onerror = () => reject(transaction.error);
    });
}

// C# calls these.
window.meowtineSave = {
    read: () => run('readonly', store => store.get('main')),
    write: text => run('readwrite', store => store.put(text, 'main')).then(() => undefined),
    readEmail: () => run('readonly', store => store.get('email')),
    writeEmail: email => run('readwrite', store => store.put(email, 'email')).then(() => undefined),
    clear: () => run('readwrite', store => store.clear()).then(() => undefined)
};
