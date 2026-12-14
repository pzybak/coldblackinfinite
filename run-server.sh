#!/bin/sh
# Run a server without a screen. usage: ./run-server.sh [FOLDER]
cd "$(dirname "$0")" || exit 1
exec dotnet run -c Release --project server -- "$@"
