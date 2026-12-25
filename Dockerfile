FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["InvestorChat/InvestorChat.Domain/InvestorChat.Domain.csproj", "InvestorChat/InvestorChat.Domain/"]
COPY ["InvestorChat/InvestorChat.Application/InvestorChat.Application.csproj", "InvestorChat/InvestorChat.Application/"]
COPY ["InvestorChat/InvestorChat.Infrastructure/InvestorChat.Infrastructure.csproj", "InvestorChat/InvestorChat.Infrastructure/"]
COPY ["InvestorChat/InvestorChat.Client/InvestorChat.Client.csproj", "InvestorChat/InvestorChat.Client/"]
COPY ["InvestorChat/InvestorChat.Server/InvestorChat.Server.csproj", "InvestorChat/InvestorChat.Server/"]
RUN dotnet restore "InvestorChat/InvestorChat.Server/InvestorChat.Server.csproj"

COPY . .
RUN dotnet publish "InvestorChat/InvestorChat.Server/InvestorChat.Server.csproj" -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "InvestorChat.Server.dll"]