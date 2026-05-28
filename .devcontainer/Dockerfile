FROM mcr.microsoft.com/devcontainers/dotnet:dev-8.0-noble

# -----------------------------------------------------
# Install Microsoft SQLCMD (ODBC + tools)
# -----------------------------------------------------
USER root

# Add Microsoft package repository for SQL tools
RUN apt-get update && apt-get install -y curl gnupg

RUN curl -sSL -O https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb && dpkg -i packages-microsoft-prod.deb

RUN apt-get update && \
    ACCEPT_EULA=Y apt-get install -y \
        msodbcsql18 \
        mssql-tools18

# Add sqlcmd to PATH for all users
ENV PATH="$PATH:/opt/mssql-tools18/bin"

# -----------------------------------------------------
# Install dotnet-ef as root
# -----------------------------------------------------
RUN dotnet tool install --global dotnet-ef --version 8.0.0

# -----------------------------------------------------
# Install dotnet-ef for vscode user
# -----------------------------------------------------
USER vscode
RUN dotnet tool install --global dotnet-ef --version 8.0.0

ENV PATH="${PATH}:/home/vscode/.dotnet/tools"

# -----------------------------------------------------
# Switch back to root and verify
# -----------------------------------------------------
USER root
RUN export PATH="${PATH}:/home/vscode/.dotnet/tools:/root/.dotnet/tools" && dotnet ef --version && sqlcmd -?

