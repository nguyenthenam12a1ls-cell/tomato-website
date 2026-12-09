FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Tomato.sln ./
COPY Tomato.Domain/Tomato.Domain.csproj Tomato.Domain/
COPY Tomato.Application/Tomato.Application.csproj Tomato.Application/
COPY Tomato.Infrastructure/Tomato.Infrastructure.csproj Tomato.Infrastructure/
COPY Tomato.Api/Tomato.Api.csproj Tomato.Api/
COPY Tomato.ServiceDefaults/Tomato.ServiceDefaults.csproj Tomato.ServiceDefaults/
COPY Tomato.Tests/Tomato.Tests.csproj Tomato.Tests/
RUN dotnet restore Tomato.Api/Tomato.Api.csproj

COPY . .
RUN dotnet publish Tomato.Api/Tomato.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .
RUN mkdir -p /app/uploads /app/logs

ENV ASPNETCORE_URLS=http://+:4000
ENV ASPNETCORE_ENVIRONMENT=Production
ENV Storage__ReadPath=/app/uploads
ENV Storage__WritePath=/app/uploads

EXPOSE 4000
ENTRYPOINT ["dotnet", "Tomato.Api.dll"]
