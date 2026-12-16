
# This is the build stage of my application
# This starts by pulling sdk image from Microsoft, setting a working directory where 
# the .csproj is copied and the docker restore commands is run so it would import 
# all the necessary NuGet packages
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ThreeTierApi.csproj ./

RUN dotnet restore

# Once all the packages are imported, the rest of the app is copied insisde /src
# and the dotnet public with --no-restore is ran

COPY . ./

RUN dotnet publish -c Release -o /app/publish --no-restore

# Once the docket publish is finished and the publish directory is copied from previos stage
# The aspnet image is pulled as final to expose the 8080 port and start the application
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app    

COPY --from=build /app/publish .

EXPOSE 8080

# Dotnet images usually have a default app user, the container doesn't run as root if we set it
USER app

ENTRYPOINT ["dotnet", "ThreeTierApi.dll"]