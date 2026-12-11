// File nesneleri ve önizleme adresleri tarayıcıda kalır. .NET'e yalnızca üstbilgi gönderilir.
const queues = new Map();
export function attach(id, input, dotnet, multiple, maxFiles, maxBytes) {
    const state = { input, dotnet, multiple, maxFiles, maxBytes, files: new Map(), listener: null };
    state.listener = async () => {
        const selected = [...input.files];
        input.value = "";
        if (!multiple) clear(id);
        let error = "";
        for (const file of selected) {
            if (state.files.size >= (multiple ? maxFiles : 1)) { error = "Dosya sayısı sınırı aşıldı."; break; }
            if (!file.size || file.size > maxBytes) { error = "Dosya boyutu uygun değil."; continue; }
            const key = crypto.randomUUID();
            const preview = file.type.startsWith("image/") ? URL.createObjectURL(file) : null;
            state.files.set(key, { file, preview });
        }
        await notify(state, error);
    };
    queues.set(id, state);
    input.addEventListener("change", state.listener);
}
async function notify(state, error = "") {
    await state.dotnet.invokeMethodAsync("SelectionChanged", [...state.files].map(([id, x]) =>
        ({ id, name: x.file.name, size: x.file.size, type: x.file.type, preview: x.preview })), error);
}
export function openStream(id, key) {
    const entry = queues.get(id)?.files.get(key);
    if (!entry) throw new Error("Dosya seçimi bulunamadı.");
    // IJSStreamReference dönüşümünü Blazor yapar; burada File/Blob nesnesi döndürülür.
    return entry.file;
}
export async function remove(id, key) {
    const state = queues.get(id); if (!state) return;
    const entry = state.files.get(key); if (entry?.preview) URL.revokeObjectURL(entry.preview);
    state.files.delete(key); await notify(state);
}
export function clear(id) {
    const state = queues.get(id); if (!state) return;
    for (const entry of state.files.values()) if (entry.preview) URL.revokeObjectURL(entry.preview);
    state.files.clear(); state.input.value = "";
}
export function lock(id, value) { const state=queues.get(id);if(state)state.input.disabled=value; }
export function dispose(id) {
    const state=queues.get(id);if(!state)return;
    state.input.removeEventListener("change",state.listener);clear(id);queues.delete(id);
}
