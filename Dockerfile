FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["DotNet Starter Template/DotNet Starter Template.csproj", "DotNet Starter Template/"]
COPY ["DotNet Starter Template.Tests/DotNet Starter Template.Tests.csproj", "DotNet Starter Template.Tests/"]
RUN dotnet restore "DotNet Starter Template/DotNet Starter Template.csproj"

COPY . .
WORKDIR "/src/DotNet Starter Template"
RUN dotnet build "DotNet Starter Template.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "DotNet Starter Template.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "DotNet Starter Template.dll"]

