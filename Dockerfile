FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY HtmlToPdf/HtmlToPdf.csproj HtmlToPdf/
RUN dotnet restore HtmlToPdf/HtmlToPdf.csproj
COPY HtmlToPdf/ HtmlToPdf/
RUN dotnet publish HtmlToPdf/HtmlToPdf.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS runtime

# The .NET 10 GA runtime images are Ubuntu-based, and Ubuntu's "chromium" package is a transitional stub that redirects
# to a snap, which cannot run in a container. Google Chrome stable is a real .deb, so apt resolves its full native
# dependency closure - the exact thing minimal serverless images cannot provide. Fonts match common CSS stacks.
#
# No apt-get autoremove here: it strips libpng16, libwebp and libxml2, which Chrome links against at runtime.
RUN apt-get update \
    && apt-get install -y --no-install-recommends wget gnupg ca-certificates \
    && wget -qO- https://dl.google.com/linux/linux_signing_key.pub | gpg --dearmor -o /usr/share/keyrings/google-chrome.gpg \
    && echo "deb [arch=amd64 signed-by=/usr/share/keyrings/google-chrome.gpg] https://dl.google.com/linux/chrome/deb/ stable main" \
        > /etc/apt/sources.list.d/google-chrome.list \
    && apt-get update \
    && apt-get install -y --no-install-recommends google-chrome-stable fonts-dejavu-core fonts-liberation \
    && rm -rf /var/lib/apt/lists/* \
    && /usr/bin/google-chrome-stable --version

ENV Renderer__ExecutablePath=/usr/bin/google-chrome-stable \
    ASPNETCORE_URLS=http://+:8080 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

WORKDIR /app
COPY --from=build /app .

RUN useradd --create-home --shell /usr/sbin/nologin renderer && chown -R renderer /app
USER renderer

EXPOSE 8080
ENTRYPOINT ["dotnet", "HtmlToPdf.dll"]
