FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Task6/Task6.csproj ./
RUN dotnet restore
COPY Task6/ ./
RUN dotnet publish -c Release --no-restore -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

RUN apt-get update && \
    apt-get install -y --no-install-recommends ffmpeg fonts-liberation2 && \
    rm -rf /var/lib/apt/lists/*

COPY --from=build /out/ ./
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
USER app
ENTRYPOINT ["dotnet", "Task6.dll"]
