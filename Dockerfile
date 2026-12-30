FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/FineBank.Domain/FineBank.Domain.csproj src/FineBank.Domain/
COPY src/FineBank.Application/FineBank.Application.csproj src/FineBank.Application/
COPY src/FineBank.Infrastructure.DAL.PostgreSql/FineBank.Infrastructure.DAL.PostgreSql.csproj src/FineBank.Infrastructure.DAL.PostgreSql/
COPY src/FineBank.Infrastructure.Notifications.Email/FineBank.Infrastructure.Notifications.Email.csproj src/FineBank.Infrastructure.Notifications.Email/
COPY src/FineBank.Infrastructure.OpenBanking.Plaid/FineBank.Infrastructure.OpenBanking.Plaid.csproj src/FineBank.Infrastructure.OpenBanking.Plaid/
COPY src/FineBank.Presentation.WebApi/FineBank.Presentation.WebApi.csproj src/FineBank.Presentation.WebApi/
RUN dotnet restore src/FineBank.Presentation.WebApi

COPY src/ src/
RUN cp src/FineBank.Presentation.WebApi/appsettings.example.json src/FineBank.Presentation.WebApi/appsettings.json
RUN dotnet publish src/FineBank.Presentation.WebApi -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./

RUN mkdir /keys && chown $APP_UID /keys
USER $APP_UID

EXPOSE 8443
ENTRYPOINT ["dotnet", "FineBank.Presentation.WebApi.dll"]
