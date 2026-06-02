# Project Structure - المؤسسة

## Solution Structure

```
Istijara-Server-Side/
├── AlMuasasa.Domain/              # Domain Layer (Core Business Logic)
├── AlMuasasa.Application/          # Application Layer (Use Cases, CQRS)
├── AlMuasasa.Infrastructure/      # Infrastructure Layer (Data Access)
├── AlMuasasa.Web/                  # Web Layer (MVC)
├── ARCHITECTURE.md                 # Architecture documentation
└── PROJECT_STRUCTURE.md             # This file
```

## Project Dependencies

```
AlMuasasa.Web
    ├── AlMuasasa.Application
    └── AlMuasasa.Infrastructure
            ├── AlMuasasa.Application
            └── AlMuasasa.Domain
                    └── (No dependencies)
```

## Folder Structure Details

### AlMuasasa.Domain
```
Domain/
├── Common/
│   └── BaseEntity.cs
├── Entities/
│   ├── Customer.cs
│   ├── Employee.cs
│   ├── Product.cs
│   ├── Category.cs
│   ├── Invoice.cs
│   ├── InvoiceItem.cs
│   ├── Payment.cs
│   └── Expense.cs
└── Interfaces/
    ├── IRepository.cs
    ├── IUnitOfWork.cs
    └── ITenantProvider.cs
```

### AlMuasasa.Application
```
Application/
├── Common/
│   ├── Behaviors/
│   │   └── ValidationBehavior.cs
│   ├── Interfaces/
│   │   └── IApplicationDbContext.cs
│   └── Mappings/
│       └── MappingProfile.cs
├── Features/
│   └── Customers/
│       ├── Commands/
│       │   └── CreateCustomer/
│       │       ├── CreateCustomerCommand.cs
│       │       ├── CreateCustomerCommandValidator.cs
│       │       └── CreateCustomerCommandHandler.cs
│       ├── Queries/
│       │   └── GetAllCustomers/
│       │       ├── GetAllCustomersQuery.cs
│       │       └── GetAllCustomersQueryHandler.cs
│       ├── DTOs/
│       │   └── CustomerDto.cs
│       └── Mappings/
│           └── CustomerMappingProfile.cs
└── DependencyInjection.cs
```

### AlMuasasa.Infrastructure
```
Infrastructure/
├── Data/
│   ├── ApplicationDbContext.cs
│   └── Configurations/
│       ├── CustomerConfiguration.cs
│       ├── EmployeeConfiguration.cs
│       ├── ProductConfiguration.cs
│       ├── CategoryConfiguration.cs
│       ├── InvoiceConfiguration.cs
│       ├── InvoiceItemConfiguration.cs
│       ├── PaymentConfiguration.cs
│       └── ExpenseConfiguration.cs
├── Repositories/
│   ├── Repository.cs
│   └── UnitOfWork.cs
├── Services/
│   └── TenantProvider.cs
└── DependencyInjection.cs
```

### AlMuasasa.Web
```
Web/
├── Controllers/
│   ├── BaseController.cs
│   ├── HomeController.cs
│   └── CustomersController.cs
├── Models/
│   └── Customers/
│       ├── CustomerViewModel.cs
│       ├── CreateCustomerViewModel.cs
│       └── CustomerListViewModel.cs
├── Views/
│   ├── _ViewImports.cshtml
│   ├── _ViewStart.cshtml
│   ├── Shared/
│   │   └── _Layout.cshtml
│   ├── Home/
│   │   └── Index.cshtml
│   └── Customers/
│       ├── Index.cshtml
│       └── Create.cshtml
├── wwwroot/
│   ├── css/
│   ├── js/
│   └── lib/
├── appsettings.json
└── Program.cs
```

## Key Files

### Domain Layer
- **BaseEntity.cs**: Base class for all entities with tenant support
- **Entities/**: Domain entities with business logic
- **Interfaces/**: Repository and service interfaces

### Application Layer
- **Features/**: Feature-based organization
  - **Commands/**: Write operations (CQRS)
  - **Queries/**: Read operations (CQRS)
  - **DTOs/**: Data transfer objects
  - **Mappings/**: AutoMapper profiles
- **Common/Behaviors/**: MediatR pipeline behaviors
- **DependencyInjection.cs**: Service registration

### Infrastructure Layer
- **Data/ApplicationDbContext.cs**: EF Core DbContext
- **Data/Configurations/**: EF Core entity configurations
- **Repositories/**: Repository implementations
- **Services/**: Infrastructure services (TenantProvider, etc.)
- **DependencyInjection.cs**: Infrastructure service registration

### Web Layer
- **Controllers/**: MVC controllers (thin, delegate to MediatR)
- **Models/**: ViewModels (not DTOs)
- **Views/**: Razor views (RTL, Arabic)
- **Program.cs**: Application startup and configuration

## Next Steps

1. **Fix Entity Setters**: Make setters accessible to EF Core (protected or public)
2. **Add Missing Entity Configurations**: Complete all entity configurations
3. **Add Migrations**: Create initial database migration
4. **Add Identity**: User authentication and authorization
5. **Add More Features**: Employees, Products, Invoices, etc.
6. **Add Validation**: Complete FluentValidation rules
7. **Add Localization Resources**: Arabic resource files
8. **Add Error Handling**: Global error handling middleware
9. **Add Logging**: Structured logging
10. **Add Tests**: Unit and integration tests
