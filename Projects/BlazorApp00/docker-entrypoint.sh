#!/bin/sh
set -eu
# Proje adı değişse de yayımlanan tek uygulamayı bulur.
set -- /app/*.runtimeconfig.json
if [ "$#" -ne 1 ] || [ ! -f "$1" ]; then
    echo "Tek uygulama runtimeconfig dosyası bekleniyor." >&2
    exit 1
fi
exec dotnet "${1%.runtimeconfig.json}.dll"
