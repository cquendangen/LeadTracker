#!/bin/bash

set -e

NGROK_URL="izayah-plusher-lesli.ngrok-free.dev"
API_PORT=5030
PROJECT="LeadTracker.Api"

cleanup() {
    echo ""
    echo "Shutting down..."
    kill "$API_PID" 2>/dev/null
    exit 0
}

trap cleanup SIGINT SIGTERM

echo "Starting $PROJECT..."
dotnet run --project "$PROJECT" --launch-profile http 2>&1 | sed 's/^/[API] /' &
API_PID=$!

echo "Waiting for API to start on port $API_PORT..."
until curl -s "http://localhost:$API_PORT" > /dev/null 2>&1; do
    sleep 1
done

echo "API is up."
echo ""
echo "Starting ngrok tunnel → https://$NGROK_URL"
echo "Press Ctrl+C to stop both."
echo ""

ngrok http --url="$NGROK_URL" "$API_PORT"
