# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies
COPY ["WorkoutCalendar.csproj", "./"]
RUN dotnet restore "WorkoutCalendar.csproj"

# Copy the rest of the source code and build
COPY . .
RUN dotnet build "WorkoutCalendar.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "WorkoutCalendar.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Ensure we listen on port 8080 and store DB in /data volume
EXPOSE 8080
ENV ASPNETCORE_URLS="http://+:8080"
ENV ConnectionStrings__DefaultConnection="Data Source=/data/workoutcalendar.db"

# Create a volume mount point for the database
VOLUME /data

# Copy the published app
COPY --from=publish /app/publish .

# Run the application
ENTRYPOINT ["dotnet", "WorkoutCalendar.dll"]
