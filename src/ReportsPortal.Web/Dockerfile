# Runtime-build image: at container start it pulls the repository from GitHub,
# builds it with the .NET SDK and runs the app. Rebuilding only requires a
# container restart, not an image rebuild.
#
# Environment variables:
#   REPO_URL     Git repository to pull (default: this project on GitHub)
#   REPO_BRANCH  Branch to check out (default: master)
#   GITHUB_TOKEN Token for private repositories (optional)
FROM mcr.microsoft.com/dotnet/sdk:9.0

RUN apt-get update && apt-get install -y --no-install-recommends git \
    && rm -rf /var/lib/apt/lists/*

ENV REPO_URL=https://github.com/malabdali/consultant_reports.git \
    REPO_BRANCH=master \
    ASPNETCORE_URLS=http://+:8080 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1

WORKDIR /app
RUN mkdir -p /app/storage /src

COPY <<'EOF' /entrypoint.sh
#!/bin/sh
set -e

url="$REPO_URL"
if [ -n "$GITHUB_TOKEN" ]; then
    url=$(echo "$url" | sed "s#https://#https://x-access-token:${GITHUB_TOKEN}@#")
fi

if [ -d /src/.git ]; then
    echo ">> Updating repository ($REPO_BRANCH)…"
    git -C /src remote set-url origin "$url"
    git -C /src fetch --depth 1 origin "$REPO_BRANCH"
    git -C /src checkout -f "$REPO_BRANCH"
    git -C /src reset --hard "origin/$REPO_BRANCH"
else
    echo ">> Cloning repository ($REPO_BRANCH)…"
    git clone --depth 1 --branch "$REPO_BRANCH" "$url" /src
fi

echo ">> Building…"
dotnet publish /src/src/ReportsPortal.Web/ReportsPortal.Web.csproj -c Release -o /app/publish

echo ">> Starting…"
cd /app/publish
# Extra container args are passed to the app (e.g. `seed-admin`).
exec dotnet ReportsPortal.Web.dll "$@"
EOF
RUN chmod +x /entrypoint.sh

EXPOSE 8080
ENTRYPOINT ["/entrypoint.sh"]
