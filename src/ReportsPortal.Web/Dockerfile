FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/ReportsPortal.Core/ReportsPortal.Core.csproj", "src/ReportsPortal.Core/"]
COPY ["src/ReportsPortal.Infrastructure/ReportsPortal.Infrastructure.csproj", "src/ReportsPortal.Infrastructure/"]
COPY ["src/ReportsPortal.Web/ReportsPortal.Web.csproj", "src/ReportsPortal.Web/"]
RUN dotnet restore "src/ReportsPortal.Web/ReportsPortal.Web.csproj"
COPY src/ src/
RUN dotnet publish "src/ReportsPortal.Web/ReportsPortal.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/storage && chown -R $APP_UID /app/storage
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ReportsPortal.Web.dll"]
