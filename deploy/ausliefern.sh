#!/bin/bash
# Installiert ein Paket aus der Standardeingabe und schaltet um. Kommt der Dienst nicht
# hoch, bleibt der vorherige Stand aktiv.
#
# Liegt auf dem Server als /usr/local/sbin/ekey-ausliefern und gehört root. Der
# Deploy-Nutzer darf per sudo nur dieses Skript ohne Argumente aufrufen, siehe deploy/README.md.
#
#   ekey-ausliefern < paket.tar.gz     neuen Stand ausliefern
#   ekey-ausliefern zurueck            auf den vorherigen Stand zurück
set -euo pipefail
umask 022
export PATH=/usr/sbin:/usr/bin:/sbin:/bin

BASIS=/opt/ekey-manager
VERSIONEN=$BASIS/versionen
AKTUELL=$BASIS/aktuell
HEALTH=http://127.0.0.1:5110/health

abbruch() { echo "Abgebrochen: $*" >&2; exit 1; }

umschalten() {
    ln -sfn "$1" "$AKTUELL.neu"
    # Ein Umbenennen, damit nginx nie ohne Oberfläche dasteht.
    mv -T "$AKTUELL.neu" "$AKTUELL"
    systemctl restart ekey-manager
}

bereit() {
    for _ in $(seq 30); do
        curl -fsS --max-time 2 "$HEALTH" > /dev/null 2>&1 && return 0
        sleep 1
    done
    return 1
}

[[ $EUID -eq 0 ]] || abbruch "Das Skript braucht root."
exec 9> /run/lock/ekey-ausliefern
flock -n 9 || abbruch "Es läuft bereits eine Auslieferung."
mkdir -p "$VERSIONEN"
vorher=$(readlink "$AKTUELL" || true)

if [[ ${1:-} == zurueck ]]; then
    ziel=$(find "$VERSIONEN" -mindepth 1 -maxdepth 1 -type d ! -name '*.unfertig' | sort | awk -v a="$vorher" '$0 < a' | tail -n 1)
    [[ -n $ziel ]] || abbruch "Es gibt keinen früheren Stand."
else
    ziel=$VERSIONEN/$(date -u +%Y%m%dT%H%M%SZ)
    [[ ! -e $ziel ]] || abbruch "Diesen Stand gibt es schon."
    # Ein halb entpacktes Paket heißt anders und wird nie aktiv.
    trap 'rm -rf "$ziel.unfertig"' EXIT
    mkdir "$ziel.unfertig"
    tar -xz --no-same-owner --no-same-permissions -C "$ziel.unfertig"
    [[ -z $(find "$ziel.unfertig" ! -type f ! -type d) ]] || abbruch "Das Paket enthält etwas anderes als Dateien und Ordner."
    [[ -f $ziel.unfertig/backend/EKeyManager.Backend.dll ]] || abbruch "Im Paket fehlt das Backend."
    [[ -f $ziel.unfertig/oberflaeche/index.html ]] || abbruch "Im Paket fehlt die Oberfläche."
    chmod -R u=rwX,go=rX "$ziel.unfertig"
    mv "$ziel.unfertig" "$ziel"
fi

umschalten "$ziel"
if ! bereit; then
    # Kein Auszug aus dem Journal: Diese Ausgabe landet im öffentlichen Protokoll von GitHub.
    echo "Einzelheiten auf dem Server: journalctl -u ekey-manager -n 50" >&2
    [[ -n $vorher ]] || abbruch "Der Dienst antwortet nicht. Einen früheren Stand gibt es nicht."
    umschalten "$vorher"
    bereit && abbruch "Der neue Stand antwortet nicht. Der vorherige läuft wieder."
    abbruch "Weder der neue noch der vorherige Stand antwortet."
fi
echo "Aktiv: $(basename "$ziel")"
curl -fsS --max-time 5 "$HEALTH/datenbank" > /dev/null 2>&1 || echo "Achtung: Die Datenbank ist nicht erreichbar."

# Fünf Stände reichen als Rückweg.
find "$VERSIONEN" -mindepth 1 -maxdepth 1 -type d | sort | head -n -5 | while read -r alt; do
    [[ $alt == "$ziel" ]] || rm -rf "$alt"
done
