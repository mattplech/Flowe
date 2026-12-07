# SPDX-License-Identifier: AGPL-3.0-or-later
#
# One image with the backend and the web app, built from source by `docker compose up --build`
# (ADR 0026). Base images are pinned by digest; Dependabot proposes updates.

# 1. The web app
FROM node:26.13.1-trixie-slim@sha256:abe7e5a82b61a8ef67b315b85497c9e65173387ccf2f4a029248184b8e020be5 AS web
WORKDIR /src/web
COPY web/package.json web/package-lock.json web/.npmrc ./
RUN npm ci
COPY web/ ./
# The ordering-key vectors that the web app's tests share with the backend's; the build type-checks them.
COPY tests/shared/ /src/tests/shared/
RUN npm run build

# 2. The backend, serving the web app from wwwroot
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble@sha256:cf3f65c82e25016f002204a1940137934f5a368b4fa7084b6b744b08a4832eff AS backend
WORKDIR /src
# Restore from the project and lock files alone, so this layer is reused while only code changes.
COPY global.json nuget.config Directory.Build.props Directory.Packages.props BannedSymbols.txt .editorconfig ./
COPY src/Flowe.Domain/Flowe.Domain.csproj src/Flowe.Domain/packages.lock.json src/Flowe.Domain/
COPY src/Flowe.Application/Flowe.Application.csproj src/Flowe.Application/packages.lock.json src/Flowe.Application/
COPY src/Flowe.Infrastructure/Flowe.Infrastructure.csproj src/Flowe.Infrastructure/packages.lock.json src/Flowe.Infrastructure/
COPY src/Flowe.Api/Flowe.Api.csproj src/Flowe.Api/packages.lock.json src/Flowe.Api/
COPY src/Flowe.Mcp/Flowe.Mcp.csproj src/Flowe.Mcp/packages.lock.json src/Flowe.Mcp/
COPY src/Flowe.Web/Flowe.Web.csproj src/Flowe.Web/packages.lock.json src/Flowe.Web/
RUN dotnet restore src/Flowe.Web/Flowe.Web.csproj --locked-mode
COPY src/ src/
# The SDK records the commit in the version, and the Source code link points to it (ADR 0026).
COPY .git/ .git/
COPY --from=web /src/web/dist/ src/Flowe.Web/wwwroot/
# The OpenAPI documents are committed; generating them here would start the app during the build.
RUN dotnet publish src/Flowe.Web/Flowe.Web.csproj --configuration Release --no-restore --output /app \
    -p:OpenApiGenerateDocuments=false
RUN mkdir -p /data/files /data/keys

# 3. The runtime: no shell, not root, with the time-zone database and ICU ("-extra")
FROM mcr.microsoft.com/dotnet/aspnet:10.0.15-noble-chiseled-extra@sha256:c8dd08a50d8ffd19bd8da72edee05a7ac15b486a5b1869cf46fdb370bf1fbc76
WORKDIR /app
COPY --from=backend /app ./
COPY --from=backend --chown=$APP_UID:$APP_UID /data /data
# `flowe` runs the app and its subcommands, e.g. `docker compose exec flowe flowe healthcheck`.
ENV PATH=/app:/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["flowe"]
