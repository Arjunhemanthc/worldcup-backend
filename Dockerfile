# Stage 1: Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project file and restore dependencies
COPY worldcup-api.csproj ./
RUN dotnet restore

# Copy all source files and publish the compiled release
COPY . ./
RUN dotnet publish -c Release -o /app/publish

# Stage 2: Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

# Matches your exact project DLL name
ENTRYPOINT ["dotnet", "worldcup-api.dll"]