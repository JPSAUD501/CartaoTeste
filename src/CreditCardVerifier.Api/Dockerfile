FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["CreditCardVerifier.sln", "."]
COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["global.json", "."]
COPY ["src/CreditCardVerifier.Api/CreditCardVerifier.Api.csproj", "src/CreditCardVerifier.Api/"]
COPY ["src/CreditCardVerifier.Application/CreditCardVerifier.Application.csproj", "src/CreditCardVerifier.Application/"]
COPY ["src/CreditCardVerifier.Domain/CreditCardVerifier.Domain.csproj", "src/CreditCardVerifier.Domain/"]
COPY ["src/CreditCardVerifier.Infrastructure/CreditCardVerifier.Infrastructure.csproj", "src/CreditCardVerifier.Infrastructure/"]
COPY ["src/CreditCardVerifier.Consumer/CreditCardVerifier.Consumer.csproj", "src/CreditCardVerifier.Consumer/"]

RUN dotnet restore "src/CreditCardVerifier.Api/CreditCardVerifier.Api.csproj"

COPY . .
RUN dotnet publish "src/CreditCardVerifier.Api/CreditCardVerifier.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "CreditCardVerifier.Api.dll"]
