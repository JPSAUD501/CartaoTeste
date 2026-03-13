FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["CreditCardVerifier.sln", "."]
COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]
COPY ["global.json", "."]
COPY ["src/CreditCardVerifier.Consumer/CreditCardVerifier.Consumer.csproj", "src/CreditCardVerifier.Consumer/"]
COPY ["src/CreditCardVerifier.Application/CreditCardVerifier.Application.csproj", "src/CreditCardVerifier.Application/"]
COPY ["src/CreditCardVerifier.Domain/CreditCardVerifier.Domain.csproj", "src/CreditCardVerifier.Domain/"]
COPY ["src/CreditCardVerifier.Infrastructure/CreditCardVerifier.Infrastructure.csproj", "src/CreditCardVerifier.Infrastructure/"]

RUN dotnet restore "src/CreditCardVerifier.Consumer/CreditCardVerifier.Consumer.csproj"

COPY . .
RUN dotnet publish "src/CreditCardVerifier.Consumer/CreditCardVerifier.Consumer.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "CreditCardVerifier.Consumer.dll"]
