# EduSphereEF – Full Stack Web Application

## 1. Project Overview
EduSphereEF is a full-stack course management web application designed to provide separate functionalities for teachers and students.

## 2. Technologies Used
- IDE: Microsoft Visual Studio 2022
- Backend: ASP.NET Core Web API
- Frontend: React JS
- ORM: Entity Framework Core
- Database: Microsoft SQL Server
- Authentication: JWT
- Password Recovery: SMTP
- Hosting: IIS Express
- Version Control: Git and GitHub

## 3. Application Architecture
React Frontend → REST API → Service Layer → Repository Layer → Entity Framework Core → SQL Server

## 4. Implemented Features
- Teacher and student registration and authentication
- Role-based authorization
- Course CRUD operations
- Separate teacher and student dashboards
- Dashboard analytics
- Advanced course search and filtering
- Light and dark themes
- Forgot password using SMTP
- Course bookmarks
- Academic calendar
- CSV export
- Profile and settings
- Responsive user interface

## 5. Testing
- Backend unit testing using xUnit
- Frontend testing using Jest
- REST API testing using Swagger
- Browser automation testing using Selenium and ChromeDriver
- Code coverage analysis

## 6. Security
- JWT-based authentication
- Password hashing
- Role-based access control
- Password recovery rate limiting
- Secure configuration using .NET User Secrets
- HTTPS communication

## 7. Source Control
Git and GitHub were used for source control. Separate branches were maintained for implementation, testing and UI enhancement.

## 8. Deployment
The React production build is served through the ASP.NET Core application using IIS Express.

## 9. Conclusion
EduSphereEF integrates frontend development, backend REST APIs, Entity Framework Core, SQL Server, authentication, automated testing and version control into a full-stack web application.