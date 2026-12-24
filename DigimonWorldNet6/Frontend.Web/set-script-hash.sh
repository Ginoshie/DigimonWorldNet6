#!/usr/bin/env bash
# Fills in the hash of the import map of a published index.html in the Content-Security-Policy of staticwebapp.config.json.
set -euo pipefail
cd "$1"

# Browsers hash the text between the tags with \n line ends.
hash=$(tr -d '\r' < index.html | perl -0777 -ne 'print $1 if /<script type="importmap">(.*?)<\/script>/s' | openssl dgst -sha256 -binary | openssl base64)

if [ "$(grep -c '<script type="importmap">{' index.html)" != 1 ] || [ "$(grep -c 'sha256-IMPORTMAP' staticwebapp.config.json)" != 1 ]; then
    echo "::error::No import map in index.html, or no sha256-IMPORTMAP in staticwebapp.config.json"
    exit 1
fi

sed -i "s|sha256-IMPORTMAP|sha256-$hash|" staticwebapp.config.json

# Compressed copies of the file from before the change.
rm -f staticwebapp.config.json.br staticwebapp.config.json.gz
