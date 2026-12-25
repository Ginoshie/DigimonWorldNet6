#!/usr/bin/env bash
# Fills in the hash of the import map of a published index.html in the Content-Security-Policy of _headers.
set -euo pipefail
cd "$1"

# Browsers hash the text between the tags with \n line ends.
hash=$(tr -d '\r' < index.html | perl -0777 -ne 'print $1 if /<script type="importmap">(.*?)<\/script>/s' | openssl dgst -sha256 -binary | openssl base64)

if [ "$(grep -c '<script type="importmap">{' index.html)" != 1 ] || [ "$(grep -c 'sha256-IMPORTMAP' _headers)" != 1 ]; then
    echo "::error::No import map in index.html, or no sha256-IMPORTMAP in _headers"
    exit 1
fi

sed -i "s|sha256-IMPORTMAP|sha256-$hash|" _headers

# Compressed copies of the file from before the change.
rm -f _headers.br _headers.gz
