# LAGOON

LAGOON — **Lagoon Activities, Ground Organization, and Ordering Navigator** — is a web-based food pre-ordering and campus activity platform for the PUP Main Campus Lagoon.

The system allows students and staff to browse food stalls, submit pre-orders, track order status, view campus activities, and read announcements. Approved vendors can manage their stall and process orders, while System Admins manage vendor applications, activity posts, and announcements.

## Technology Stack

- ASP.NET Core MVC
- .NET 10
- Entity Framework Core
- Microsoft SQL Server / LocalDB
- ASP.NET Core Identity
- Bootstrap
- Custom CSS and responsive layouts

## User Roles

### Student/Staff

- Register using a PUP email address
- Browse food stalls and menus
- Submit pre-orders
- Track orders
- View approved events and Latags
- Submit event and Latag posts
- View public announcements

### Vendor

- Submit a vendor and stall application
- Access the vendor portal after admin approval
- Manage menu items and stall availability
- Process incoming pre-orders
- Publish announcements for their own stall

### System Admin

- Review and approve or reject vendor applications
- Review, approve, and reject event and Latag posts
- Create campus-wide announcements
- Manage published announcements
- Monitor the system's administrative dashboard

## Main Features

- Role-based authentication and authorization
- Responsive shared application layout
- Student/Staff, Vendor, and System Admin portals
- Food stall and menu browsing
- Customer pre-ordering and order tracking
- Vendor order processing
- Stall availability management
- Event and Latag submission
- Admin event and Latag post review
- Public event and Latag listings
- Admin and vendor announcements
- Public announcement display with source identification
- Mobile-friendly interface

## Project Structure

```text
LAGOON/
├── Authorization/       Authorization requirements and handlers
├── Constants/           Shared role names, policies, and system constants
├── Controllers/         MVC controllers
├── Data/                EF Core DbContext and seeders
├── Migrations/          EF Core database migrations
├── Models/              Database entities and form models
├── Services/            Shared application services and repositories
├── ViewModels/          View-specific models
├── Views/               Razor views grouped by feature
├── wwwroot/             CSS, JavaScript, Bootstrap, and static assets
├── appsettings.json     Application and database configuration
└── Program.cs           Application startup and service configuration
```

## Requirements

Install the following before running the project:

- .NET 10 SDK
- SQL Server LocalDB or another compatible SQL Server instance
- Visual Studio 2026 or a compatible .NET IDE
- Entity Framework Core CLI tools

Check the installed .NET SDK:

```powershell
dotnet --version
```

Install the EF Core command-line tool if needed:

```powershell
dotnet tool install --global dotnet-ef
```

## Configuration

The default connection string is located in:

```text
LAGOON/appsettings.json
```

The default configuration uses SQL Server LocalDB:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=LagoonDb;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Update the connection string if you are using a different SQL Server instance.

Do not commit passwords, API keys, or other sensitive credentials to the repository.

## Database Setup

From the directory containing `LAGOON.csproj`, restore the project and apply the migrations:

```powershell
dotnet restore
dotnet ef database update
```

If a new entity has been added and does not yet have a migration, create one first:

```powershell
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

Example:

```powershell
dotnet ef migrations add AddAnnouncements
dotnet ef database update
```

## Running the Application

From the directory containing `LAGOON.csproj`, run:

```powershell
dotnet restore
dotnet build
dotnet run
```

Open the HTTPS URL shown in the terminal, usually similar to:

```text
https://localhost:xxxx
```

The project can also be opened through:

```text
LAGOON.slnx
```

## Development Workflow

1. Pull the latest changes from the shared repository.
2. Create a feature branch for your issue.
3. Make changes within the relevant controller, model, service, and view files.
4. Add or update EF Core migrations for database changes.
5. Run the build and test the affected user flow.
6. Commit using a clear conventional commit message.
7. Open a pull request targeting the `dev` branch.

Example branch name:

```text
feature/issue-27-announcements
```

Example commit message:

```text
feat(announcements): implement vendor and admin announcements
```

## UI Design Direction

The LAGOON interface follows a warm editorial design system inspired by the PUP Lagoon environment:

- Warm cream textured backgrounds
- Deep teal branding
- Sand-colored accents
- Rounded pill buttons
- Responsive Bootstrap layouts
- Glassmorphism and subtle shadows
- CSS animations with reduced-motion support

Shared design styles are primarily located in:

```text
LAGOON/wwwroot/css/site.css
```

## Testing Checklist

Before opening a pull request, verify that:

- The project builds successfully.
- Database migrations apply successfully.
- Student/Staff users cannot access vendor or admin functions.
- Pending vendors cannot access the vendor portal.
- Approved vendors can access vendor features.
- Admin-only pages reject unauthorized users.
- New posts and announcements are saved correctly.
- Only approved public content is displayed.
- The layout works on desktop and mobile screen sizes.

## Notes

- Event and Latag posts are displayed publicly only after System Admin approval.
- Announcement creation is restricted to System Admins and approved vendors.
- Vendor announcements must be associated with the vendor's own stall.
- Approval does not reserve or verify physical venue availability.
- New announcements appear after page load or refresh; separate announcement polling is not required.
