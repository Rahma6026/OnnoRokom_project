FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TrainingInstitute.slnx ./
COPY src/TrainingInstitute.Domain/TrainingInstitute.Domain.csproj src/TrainingInstitute.Domain/
COPY src/TrainingInstitute.Application/TrainingInstitute.Application.csproj src/TrainingInstitute.Application/
COPY src/TrainingInstitute.Infrastructure/TrainingInstitute.Infrastructure.csproj src/TrainingInstitute.Infrastructure/
COPY src/TrainingInstitute.API/TrainingInstitute.API.csproj src/TrainingInstitute.API/

RUN dotnet restore src/TrainingInstitute.API/TrainingInstitute.API.csproj

COPY src/ src/
RUN dotnet publish src/TrainingInstitute.API/TrainingInstitute.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TrainingInstitute.API.dll"]
