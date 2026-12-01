# Build any Fundoo service by passing its project file as PROJECT_PATH.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG PROJECT_PATH
WORKDIR /src
COPY . .
RUN test -n "$PROJECT_PATH" \
    && dotnet publish "$PROJECT_PATH" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
ARG PROJECT_PATH
ENV PROJECT_PATH=${PROJECT_PATH}
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["sh", "-c", "dotnet \"$(basename \"$PROJECT_PATH\" .csproj).dll\""]
