#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
USER app
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/QueueWorker.Worker/QueueWorker.Worker.csproj", "src/QueueWorker.Worker/"]
COPY ["src/QueueWorker.Infrastructure/QueueWorker.Infrastructure.csproj", "src/QueueWorker.Infrastructure/"]
COPY ["src/ProductsApi.Domain/ProductsApi.Domain.csproj", "src/ProductsApi.Domain/"]
COPY ["src/ProductsApi.Infrastructure/ProductsApi.Infrastructure.csproj", "src/ProductsApi.Infrastructure/"]
COPY ["src/ProductsApi.Application/ProductsApi.Application.csproj", "src/ProductsApi.Application/"]
COPY ["src/Shared.Contracts/Shared.Contracts.csproj", "src/Shared.Contracts/"]
RUN dotnet restore "./src/QueueWorker.Worker/QueueWorker.Worker.csproj"
COPY . .
WORKDIR "/src/src/QueueWorker.Worker"
RUN dotnet build "./QueueWorker.Worker.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./QueueWorker.Worker.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "QueueWorker.Worker.dll"]