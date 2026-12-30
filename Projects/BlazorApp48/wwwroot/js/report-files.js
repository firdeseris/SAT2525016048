export async function objectUrl(stream, type) {
    return URL.createObjectURL(new Blob([await stream.arrayBuffer()], { type }));
}
export function download(url, name) {
    const link = document.createElement("a"); link.href = url; link.download = name;
    document.body.appendChild(link); link.click(); link.remove();
    // Tarayıcının indirmeyi başlatması için kısa süre verilir.
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}
export function revoke(url) { if(url)URL.revokeObjectURL(url); }
