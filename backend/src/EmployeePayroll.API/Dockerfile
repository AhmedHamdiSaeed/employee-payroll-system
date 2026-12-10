FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["backend/EmployeePayroll.sln", "backend/"]
COPY ["backend/src/EmployeePayroll.Domain/EmployeePayroll.Domain.csproj", "backend/src/EmployeePayroll.Domain/"]
COPY ["backend/src/EmployeePayroll.Application/EmployeePayroll.Application.csproj", "backend/src/EmployeePayroll.Application/"]
COPY ["backend/src/EmployeePayroll.Infrastructure/EmployeePayroll.Infrastructure.csproj", "backend/src/EmployeePayroll.Infrastructure/"]
COPY ["backend/src/EmployeePayroll.API/EmployeePayroll.API.csproj", "backend/src/EmployeePayroll.API/"]

RUN dotnet restore "backend/src/EmployeePayroll.API/EmployeePayroll.API.csproj"

COPY backend/ backend/
WORKDIR /src/backend/src/EmployeePayroll.API
RUN dotnet publish "EmployeePayroll.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "EmployeePayroll.API.dll"]

