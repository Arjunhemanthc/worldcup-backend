pipeline {
 
    agent any
 
    environment {
        IMAGE = "worldcup-backend-api:${BUILD_NUMBER}"
        NETWORK = "worldcup-net"
        MYSQL_CONT = "worldcup-mysql"
        API_CONT = "worldcup-backend-api"
 
        MYSQL_PWD = "root"
        // Updated to match your database name: worldcupdb
        MYSQL_DB = "worldcupdb"
    }
 
    stages {
 
        stage('Checkout') {
            steps {
                checkout scm
            }
        }
 
        stage('Build Docker Image') {
            steps {
                bat "docker build -t %IMAGE% ."
            }
        }
 
        stage('Create Network') {
            steps {
                // Hides failure if the network already exists
                bat "docker network create %NETWORK% 2>nul || exit 0"
            }
        }
 
        stage('Start MySQL') {
            steps {
                bat """
                docker rm -f %MYSQL_CONT% 2>nul
 
                docker run -d --name %MYSQL_CONT% --network %NETWORK% ^
                    -e MYSQL_ROOT_PASSWORD=%MYSQL_PWD% ^
                    -e MYSQL_DATABASE=%MYSQL_DB% ^
                    -p 3310:3306 ^
                    -v worldcup-mysql-data:/var/lib/mysql ^
                    mysql:8.0
                """
            }
        }
 
        stage('Wait for MySQL (HEALTHCHECK equivalent)') {
            steps {
                bat """
                echo Waiting for MySQL to be ready...
 
                :loop
                docker exec %MYSQL_CONT% mysqladmin ping -h localhost -uroot -p%MYSQL_PWD% >nul 2>&1
 
                IF ERRORLEVEL 1 (
                    timeout /t 5 >nul
                    goto loop
                )
 
                echo MySQL is ready!
                """
            }
        }
 
        stage('Run API with Full AppSettings') {
            steps {
                bat """
                docker rm -f %API_CONT% 2>nul
 
                docker run -d --name %API_CONT% --network %NETWORK% ^
                    -e ASPNETCORE_ENVIRONMENT=Development ^
                    -e ASPNETCORE_URLS=http://+:8080 ^
                    -e ConnectionStrings__DefaultConnection="server=%MYSQL_CONT%;port=3306;database=%MYSQL_DB%;user=root;password=%MYSQL_PWD%;AllowPublicKeyRetrieval=True;" ^
                    -e Jwt__Key="SuperSecretKeyForTodoListApplicationPleaseUseLongKey" ^
                    -e Jwt__Issuer="TodoApi" ^
                    -e Jwt__Audience="TodoApi" ^
                    -p 5097:8080 ^
                    %IMAGE%
                """
            }
        }
 
    }

    post {
        success {
            echo "======================================================="
            echo "🎉 WorldCup Backend Pipeline Built Successfully!"
            echo "Your .NET API is live at: http://localhost:5097"
            echo "Your MySQL Database local port is: 3310"
            echo "======================================================="
        }
        failure {
            echo "❌ Build Failed! Check the logs above to see which Windows step failed."
        }
    }
}