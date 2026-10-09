# Pickleball System

A web-based **Pickleball Management System** designed to manage players, courts, bookings, games, payments, and other pickleball facility operations.

## Overview

The Pickleball System provides a centralized platform for managing the day-to-day operations of a pickleball facility or community.

The system is designed with a separated frontend and backend architecture, allowing each part of the application to be developed, tested, and maintained independently.

### Main Features

* User authentication and authorization
* Role-based access control
* Player management
* Court management
* Court availability
* Court reservations
* Booking management
* Pickleball game/session management
* Game participants
* Payment management
* Dashboard
* Reports
* System settings
* Transaction and activity history

Additional features may be added as the system develops.

---

## Project Structure

```text
pickleball-system/
│
├── backend/                 # Backend API and business logic
│
├── frontend/                # Frontend web application
│
├── database/                # Database scripts, migrations, and seeds
│
├── docs/                    # Project documentation
│
├── .gitignore
├── README.md
└── ...
```

The actual project structure may evolve as development continues.

---

## Architecture

The system follows a separated application architecture:

```text
┌─────────────────────────┐
│        FRONTEND         │
│                         │
│  Web Application / UI   │
└────────────┬────────────┘
             │
             │ HTTP / HTTPS
             ▼
┌─────────────────────────┐
│         BACKEND         │
│                         │
│  REST API               │
│  Authentication         │
│  Business Logic         │
│  Validation             │
└────────────┬────────────┘
             │
             ▼
┌─────────────────────────┐
│        DATABASE         │
│                         │
│  Players                │
│  Courts                 │
│  Bookings               │
│  Games                  │
│  Payments               │
│  Users                  │
└─────────────────────────┘
```

---

## Core Modules

### Authentication

Handles:

* Login
* Authentication
* Authorization
* User sessions/tokens
* Role-based permissions

### Players

Handles:

* Player registration
* Player profiles
* Player search
* Player status
* Booking history
* Game history

### Courts

Handles:

* Court registration
* Court status
* Court availability
* Court maintenance
* Court configuration

### Bookings

Handles:

* Court reservations
* Booking schedules
* Availability checking
* Booking confirmation
* Booking cancellation
* Booking history

The backend must prevent conflicting court reservations.

### Games

Handles:

* Game/session creation
* Game schedules
* Court assignment
* Player participation
* Game status
* Game results

### Payments

Handles:

* Payment recording
* Payment methods
* Transaction amounts
* Payment history
* Payment status

### Dashboard

Provides operational information such as:

* Today's bookings
* Today's games
* Available courts
* Occupied courts
* Total players
* Revenue
* Upcoming bookings
* Recent transactions

### Reports

Provides reports and summaries for system operations.

---

## Technology Stack

The exact versions are maintained in the individual project configuration files.

### Backend

The backend is implemented as a REST API.

Primary technologies currently include:

* C#
* .NET
* ASP.NET Core
* Entity Framework Core
* REST API
* Swagger / OpenAPI

### Frontend

The frontend is a separate web application that communicates with the backend API.

### Database

The system uses a relational database.

Database configuration and schema documentation are maintained separately.

---

## Development Environment

Recommended development tools include:

* Visual Studio
* Visual Studio Code
* Git
* GitHub
* Database management tools
* Modern web browser

---

## Getting Started

### 1. Clone the Repository

```bash
git clone <repository-url>
cd pickleball-system
```

### 2. Configure the Backend

Navigate to the backend directory:

```bash
cd backend
```

Configure the required application settings and database connection according to the backend configuration.

Do not commit passwords, connection strings containing credentials, API keys, or other secrets.

### 3. Configure the Database

Create the required database and apply the available migrations or database scripts.

Refer to:

```text
docs/DATABASE.md
```

for the current database structure and setup instructions.

### 4. Run the Backend

Start the backend application using the appropriate .NET command or Visual Studio configuration.

The backend exposes the REST API and Swagger/OpenAPI documentation during development.

### 5. Run the Frontend

Navigate to the frontend project:

```bash
cd frontend
```

Install the required dependencies and start the development server according to the frontend framework configuration.

### 6. Open the Application

Once both the backend and frontend are running, open the frontend application in a web browser.

---

## API Documentation

During development, the backend provides Swagger/OpenAPI documentation.

The API documentation allows developers to:

* View available endpoints
* Inspect request models
* Inspect response models
* Test API endpoints
* Test authentication-protected endpoints

The development Swagger URL is determined by the backend launch configuration.

---

## Documentation

Detailed project documentation is maintained inside the `docs` directory.

```text
docs/
│
├── SYSTEM_FLOW.md
├── DATABASE.md
├── API.md
├── DEVELOPMENT.md
└── AI-DEVELOPMENT-GUIDELINES.md
```

### System Flow

`docs/SYSTEM_FLOW.md`

Describes the overall business flow of the Pickleball System.

### Database

`docs/DATABASE.md`

Documents:

* Database tables
* Relationships
* Primary keys
* Foreign keys
* Important constraints
* Database changes

### API

`docs/API.md`

Documents:

* API endpoints
* Request models
* Response models
* Authentication
* Authorization
* API behavior

### Development

`docs/DEVELOPMENT.md`

Contains development and setup procedures.

### AI Development Guidelines

`docs/AI-DEVELOPMENT-GUIDELINES.md`

Contains the instructions and development rules used when working with AI assistants on this project.

This file is intended for development assistance and is not part of the application's runtime.

---

## Development Workflow

Before starting development:

```bash
git status
```

After completing a feature:

```bash
git status
git add .
git commit -m "Add <feature>"
git push
```

Keep commits focused on a single logical change whenever possible.

Example:

```text
Add player management API
Add player registration page
Add court availability API
Add booking validation
Add booking dashboard
```

---

## Project Development Status

The project is under active development.

Completed features should be documented here as they become stable.

Example:

```text
[ ] Project foundation
[ ] Database setup
[ ] Authentication
[ ] User management
[ ] Player management
[ ] Court management
[ ] Booking management
[ ] Game management
[ ] Payment management
[ ] Dashboard
[ ] Reports
[ ] System settings
[ ] Production deployment
```

This checklist should be updated as development progresses.

---

## Security

The following security practices are required:

* Never store plaintext passwords.
* Never commit secrets to Git.
* Never commit production database credentials.
* Validate all user input on the backend.
* Protect authenticated API endpoints.
* Apply role-based authorization.
* Use HTTPS in production.
* Keep dependencies updated.
* Do not expose sensitive internal errors to users.

---

## Contributing

Development should follow the existing project architecture and conventions.

Before modifying an existing module:

1. Understand the current implementation.
2. Determine whether the requested feature can be added without restructuring existing code.
3. Make the smallest appropriate change.
4. Test the change.
5. Update documentation when necessary.
6. Commit the completed change.

---

## License

This project is currently maintained as a private/proprietary project.

License information will be added when the project's distribution terms are finalized.

---

## Project Status

**Status:** Active Development

The Pickleball System is continuously being developed and improved. Features, architecture, database structures, and APIs may change during development.
