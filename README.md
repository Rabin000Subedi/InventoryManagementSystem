# Inventory Management System

A web-based Inventory Management System built with ASP.NET Core MVC and C#. The application helps organizations manage products, stock quantities, employees, company assets, and asset maintenance records through a centralized system.

## Application Screenshots

### Dashboard
![Dashboard](screenshots/dashboard.png)

### Products and Inventory
![Products and Inventory](screenshots/products.png)

### Asset Management
![Asset Management](screenshots/assets.png)

### Employee Management
![Employee Management](screenshots/employees.png)

### Maintenance Management
![Maintenance Management](screenshots/maintenance.png)

## Features

### Dashboard
- View an overview of inventory and asset information.
- Monitor total products and available stock.
- Identify low-stock products.
- View registered asset information and inventory value.

### Product and Inventory Management
- Add, edit, view, and manage products.
- Organize products using categories.
- Monitor stock quantities.
- Manage stock-in and stock-out operations.
- Apply validation to prevent invalid stock operations.

### Asset Management
- Register individual company assets.
- Assign assets to employees.
- Record asset returns.
- Track asset status and assignment history.
- Record lost and retired assets.
- Maintain asset maintenance history.
- Protect important historical records from accidental deletion.

### Employee Management
- Register and manage employee information.
- Search and filter employee records.
- Manage employee active and inactive status.
- Prevent deactivation or deletion when existing asset records require the employee's history.

### Authentication and Security
- User registration and login using ASP.NET Core Identity.
- Authentication required to access management features.
- Password validation and unique email requirements.

### Validation and Error Handling
- Required-field validation.
- Email and phone-number validation.
- Duplicate record checks.
- Stock quantity validation.
- Protection against invalid asset and employee operations.

## Technologies Used

| Technology | Purpose |
|---|---|
| C# | Application programming language |
| .NET 10 | Development platform |
| ASP.NET Core MVC | Web application framework |
| Razor Views | Dynamic user interface |
| Entity Framework Core 10 | Database operations |
| SQLite | Database |
| ASP.NET Core Identity | Authentication and account management |
| Bootstrap | Responsive user interface |
| HTML and CSS | Frontend structure and styling |

## Project Structure

```text
InventoryManagementSystem/
│
├── Controllers/       # Application controllers
├── Data/              # Database context
├── Migrations/        # Entity Framework migrations
├── Models/            # Application data models
├── ViewModels/        # View-specific models
├── Views/             # Razor views
├── wwwroot/           # Static files and frontend assets
│
├── Program.cs         # Application configuration
├── appsettings.json  # Application settings
├── README.md          # Project documentation
└── InventoryManagementSystem.csproj
```

## Getting Started

### Prerequisites

Before running the project, install:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio Code or another C# compatible IDE.

### Installation

**1. Clone the repository**

```bash
git clone https://github.com/YOUR-USERNAME/InventoryManagementSystem.git
```

Replace `YOUR-USERNAME` with your GitHub username and use the actual repository URL.

**2. Navigate to the project directory**

```bash
cd InventoryManagementSystem
```

**3. Restore dependencies**

```bash
dotnet restore
```

**4. Apply database migrations**

```bash
dotnet ef database update
```

If the Entity Framework command is unavailable, install the EF Core command-line tool:

```bash
dotnet tool install --global dotnet-ef
```

**5. Run the application**

```bash
dotnet run
```

Open the local URL displayed in the terminal.

Register an account through the application's registration page to access the management features.

## Database

The application uses SQLite with Entity Framework Core.

The database connection is configured in `appsettings.json`. Database migrations are stored in the `Migrations` directory and can be applied using the Entity Framework command-line tools.

The local database file is not included in the repository. It is created when the database migrations are applied.

## Privacy

The application includes a Privacy Policy page describing the information handled by the system, including account, employee, product, asset, and maintenance information.

## Future Improvements

Possible improvements for future versions include:

- Role-based access control for different user types.
- Advanced inventory reports and export functionality.
- Improved dashboard analytics.
- Automated low-stock notifications.
- Deployment to a cloud hosting platform.

## Author

Developed as a personal software development project to practise C#, ASP.NET Core MVC, database management, authentication, and full-stack web application development.
