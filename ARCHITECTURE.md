# AlMuasasa - ERP Architecture Document

## 1. فكرة المشروع كبزنس

**الشركة:** AlMuasasa (معرض الآخوة للأدوات الصحية)

**الفكرة الأساسية:**
نظام إدارة متكامل (ERP) مخصص لمعرض أدوات صحية لضبط الفواتير، المخزون، العملاء، الموردين، والموظفين بميزات متقدمة للفواتير الآجلة والسداد المتزامن مع التحليلات.

**البيانات الوصفية:**
- التخصص: أدوات صحية (سباكة، كهرباء، نجارة، وغيرها)
- المرحلة: بدء التشغيل الكامل
- طريقة العمل: نقدية وآجلة مع إدارة ديون حقيقية
- حجم النشاط: معرض متوسط/كبير

---

## 2. المعمارية والتصميم Patterns

### Architecture Style
- **Clean Architecture**
  - **Domain Layer : Data Container and Factory Methods With DDD 
  - **Infrastructure Layer:** Entity Framework Core + Unit of Work + Connection with database
  - **Business Logic Layer:** Application Services + Command Handlers
  - **Presentation Layer:** ASP.NET Core MVC + Razor Views

### Design Patterns المستخدمة

#### 1. **Layered Architecture**
النظام مقسم طبقات (Layers) بحيث كل طبقة مسؤولة عن مسؤولية محددة:
```
Presentation Layer (Views, Controllers)
  ↓
Application Layer (Services, DTOs, Commands/Queries)
  ↓
Infrastructure Layer (Database, External Services, EF Core)
  ↓
Domain Layer (Entities, Domain Logic, Interfaces)
```

#### 2. **Repository Pattern**
- تم استخدام `IApplicationDbContext` كـ Custom Repository
- بيغني عن Custom Repositories لكل Entity لأن `IApplicationDbContext` بيقدم:
  - `AddAsync`, `UpdateAsync`, `DeleteAsync`
  - `FirstOrDefaultAsync`, `FindAsync`
  - `Where`, `Select`, `Include`, `OrderBy`

#### 3. **Unit of Work Pattern**
- يتم التحكم في Transactions عبر `_uow.BeginTransactionAsync` و `_uow.CommitTransactionAsync`
- بيضمن Atomicity في العمليات المركبة (إنشاء فاتورة + تحديث المخزن + تحديث العميل)

#### 4. **Service Layer Pattern**
- كل وظيفة (Business Operation) مش موجودة في Controller
- يتم استدعاؤها عبر Services Interface
- الفوائد:
  - فصل الـ Logic عن الـ Presentation
  - إمكانية استخدام Dependency Injection
  - إمكانية Testing مستقل

#### 5. **Domain Events Pattern**
- تعتمد على `BaseEntity` بيحتفظ بـ `CreatedAt`, `UpdatedAt`, `IsActive`
- الـ Entities تخزن حالتها الداخلية (فيجورال) وتتعامل معها

#### 6. **DTO Pattern**
- DTOs (Data Transfer Objects) مسؤولة عن التنقل بين الـ Layers
- بيضمن أن البيانات التي تنتقل آمنة من التشويش
- بيحفظ الـ Entities نفسها في الـ Database

#### 7. **Command/Query Separation**
- **Commands:** عمليات إنشاء وتعديل وتحديث (Create, Update, Delete)
- **Queries:** عمليات بحث واسترجاع (GetAll, GetByCategory, Search)
- مبتاعة منا باستخدام EF Core `IQueryable` للـ Queries و Data Transfer للـ Commands

#### 8. **Repository Pattern (Abstracted)**
- `IApplicationDbContext` يعمل كـ Repository مقترح
- يوفر CRUD standard للـ Entities بدون حاجة لـ Custom Repositories

#### 9. **MediatR Pattern (إذا متشغلة)**
- إذا تم استخدام MediatR:
  - كل Command يكون Command Handler
  - البساطة في المعاملات الحدثية (Event-based)
  - حلول للـ CQRS

---

## 3. مفاهيم تصميم رياضية

### 3.1 Type Theory
- **Invariant:** كل Entity له هوية فريدة (`Id` int)
- **Closure:** الـ Entity لا يغير نوعه نهائياً
- **Subtype Polymorphism:** الفواتير لها أنواع (Sales, Purchase, Return)

### 3.2 Database Schema Normalization
- **1NF (First Normal Form):** كل Row فيها بيانات من نوع ثابت
- **2NF (Second Normal Form):** لا توجد Partial Dependencies
- **3NF (Third Normal Form):** لا توجد Transitive Dependencies

### 3.3 Transaction Properties (ACID)
- **Atomicity:** كل Operation بتتم في Transaction أو لا بتتم
- **Consistency:** الـ State دائماً صحيح ومتسق
- **Isolation:** المعاملات المعقدة مش بتتداخل
- **Durability:** البيانات بعد Commit بتتخزن بشكل دائم

---

## 4. قواعد تصميم الـ Entities

### 4.1 Entity Naming Convention
- **TableName:** `User` → `Users`
- **PropertyName:** PascalCase
- **Collection PropertyName:** Plural (بدون `I`, بدون `List`, بدون `Set`)

### 4.2 BaseEntity Convention
كل Entity يورث من `BaseEntity` وبيقوم بخصائص:
```csharp
public abstract class BaseEntity
{
    public int Id { get; protected set; }
    public DateTime CreatedAt { get; protected set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; }
}
```

### 4.3 Protected Setters
- `public property setter` للـ Properties العامة
- `protected set` للـ Properties الخاصة

### 4.4 Private Constructors
- بعض الـ Classes تحتاج Constructors خصوصية

---

## 5. Infrastructure Details

### 5.1 Database
- **SQL Server 2022**
- **Entity Framework Core 8.0**
- **Data Access:** Automatic Migrations
- **Schema:** تنظيم حسب الـ Domain Layers

### 5.2 Caching
- **In-Memory Cache:** للقيم الثابتة
- **Lazy Loading:** لـ Navigation Properties

### 5.3 Validation
- **Data Annotations:** على DTOs
- **Fluent Validation:** للـ Models

### 5.4 Dependency Injection
- **Scope:** Scoped (في الـ Application)
- **Transient:** للـ Handlers (إذا مستخدمة)

---

## 6. بنية الـ Domain Layer

### 6.1 Core Entities
1. **Customer** - العميل
2. **Supplier** - المورد
3. **Product** - المنتج
4. **Invoice** - الفاتورة
5. **InvoiceItem** - صنف الفاتورة
6. **Payment** - عملية السداد
7. **StoreSetting** - إعدادات المخزنة
8. **Employee** - الموظف
9. **Category** - التصنيف

### 6.2 Value Objects
- **InvoiceStatus** - Enum (Draft, Quotation, Finalized, Cancelled)
- **PaymentType** - Enum (Cash, Credit)
- **InvoiceType** - Enum (Sales, Purchase, Return)

---

## 7. البنية التطبيقية

### 7.1 Features
كل Functionality ضمن مجلد `Features/` مع:
- **Commands:** Data Transfer Objects (DTOs) للعمليات
- **DTOs:** كائنات البيانات
- **Interfaces:** للـ Services
- **Services:** الـ Logic
- **Handlers:** تنفيذ الـ Logic

---

## 8. التفاصيل الفنية

### 8.1 Setup
- **Framework:** ASP.NET Core 8.0
- **Runtime:** .NET 8.0
- **Authentication:** Built-in (خايف مستخدمها غير)

### 8.2 Configurations
- **appsettings.json:** App Configuration
- **Program.cs:** Dependency Injection Setup
- **EF Core Migrations:** معاملات الـ Database

---

## 9. Security Details

### 9.1 Authentication
- **JWT:** إذا تم تفعيلها
- **Session-Based:** حالياً بدون Authentication

### 9.2 Authorization
- **Role-Based:** (لو تم تطويرها)

### 9.3 Data Protection
- **Anti-Forgery Tokens:** لـ POST Requests
- **SQL Injection Protection:** من خلال EF Core Parameterized Queries

---

## 10. Logging & Monitoring

### 10.1 Logging
- **Serilog:** Logging Framework
- **Levels:** Information, Warning, Error
- **Formats:** Console + File

### 10.2 Error Handling
- **Exception Handling:** عندي نهج معين يعتمد على Custom Middleware

---

## 11. Performance Optimization

### 11.1 Query Optimization
- **Eager Loading:** استخدام `Include`
- **Projection:** استخدام `Select` للـ Queries

### 11.2 Pagination
- **Offset/Limit Pagination:** في الـ Lists

### 11.3 Caching
- **In-Memory Cache:** للبيانات الثابتة

---


## 13. Coding Standards

### 13.1 Naming Conventions
- **PascalCase للـ Classes**
- **camelCase للـ Methods و Properties**
- **INTERFACE: ALL CAPS**

### 13.2 Code Organization
- **Feature-Based:** كل Feature في مجلد مستقل
- **Single Responsibility:** كل Class فيه مسؤولية واحدة

### 13.3 Commenting
- **XML Comments:** على Classes, Methods
- **Inline Comments:** للأكواد المعقدة

---

## 14. قواعد الـ Business Logic

### 14.1 Invariants
- رقم الفاتورة فريد
- حالة الفاتورة cannot change بعد التحديث
- العميل/المورد لا يقدر يعتبر null في مواقع ضرورية

### 14.2 Edge Cases
- **Stock Zero:** لا يمكن تسجيل منتج مخزونه صفر
- **Category Null:** لا يمكن حذف Category لو فيه منتجات
- **Invoice Status:** لا يمكن تعديل الفاتورة بعد التأكيد

### 14.3 Business Rules
- لا يمكن تسجيل سداد لنفس الفاتورة أكثر من اللي عليها متبقي
- لا يمكن إنشاء فاتورة مرتجع لفاتورة مسودة
- لا يمكن إنشاء فاتورة مرتجع لفاتورة موجودة مرتجع

---

## 15. Integration Patterns

### 15.1 Database Integration
- **EF Core:** Data Access Layer
- **Migrations:** تطبيق البدائل

### 15.2 UI Integration
- **Blazor / Razor:** الـ Pages
- **Bootstrap 5:** الـ Styling
---

## 16. Infrastructure Constraints

### 16.1 Database Constraints
- **Unique Constraint:** على Invoice Items (Product + Invoice)
- **Foreign Key Constraints:** على جميع Relationships
- **Check Constraints:** على Business Logic (مثل: PaidAmount >= 0)

### 16.2 Code Constraints
- **Static Analysis:** لضمان الجودة
- **Code Review:** لكل PR
- **Git:** Version Control

---

## 17. Deployment Considerations

### 17.1 Environment Variables
- **Connection Strings:** Database Connection
- **App Settings:** لـ Logs, Emails, etc.

### 17.2 Deployment Strategy
- **CI/CD Pipeline:** للنشر التلقائي
- **Database:** Backup Daily

---

## 18. Maintenance Strategy

### 18.1 Code Maintainability
- **Feature Flags:** لتفعيل/تعطيل الـ Features
- **Configuration Files:** لكل تنظيم التجارب

### 18.2 Monitoring
- **Application Insights:** لـ Logs & Metrics
- **Error Tracking:** Sentry (لو تم إضافته)

---

## 19. Tech Stack Summary

### 19.1 Frontend
- **MVC:** HTML + Razor Views
- **Bootstrap 5:** UI Components
- **JQuery:** JavaScript Libraries
- **SweetAlert2:** Notification System
- **Select2:** Dropdowns

### 19.2 Backend
- **C# 12:** Programming Language
- **ASP.NET Core 8.0:** Framework
- **Entity Framework Core 8.0:** Database ORM
- **SQL Server 2022:** Database

### 19.3 Database
- **SQL Server 2022:** Primary Database
- **Migrations:** Database Version Control

### 19.4 Additional Tools
- **Serilog:** Logging Framework
- **MediatR:** Event-driven Architecture (إذا تم)
- **AutoMapper:** Object Mapping

---

## 20. Complete System Diagram

### High-Level Architecture
```
┌─────────────────────────────────────────────────────────────────────┐
│                         Presentation Layer                           │
│  (Views, Controllers, Razor Views, JavaScript)                      │
└───────────────────────────┬─────────────────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────────────┐
│                        Application Layer                            │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐            │
│  │ Services │  │ Commands │  │ DTOs     │  │ Handlers │            │
│  └──────────┘  └──────────┘  └──────────┘  └──────────┘            │
└───────────────────────────┬─────────────────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────────────┐
│                        Domain Layer                                 │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐            │
│  │ Entities │  │ Value    │  │ Interfaces│  │ Events   │            │
│  │          │  │ Objects  │  │          │  │          │            │
│  └──────────┘  └──────────┘  └──────────┘  └──────────┘            │
└───────────────────────────┬─────────────────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────────────┐
│                      Infrastructure Layer                            │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐            │
│  │ EF Core  │  │ Database │  │ Migrations│  │ External │            │
│  │          │  │          │  │          │  │ Services │            │
│  └──────────┘  └──────────┘  └──────────┘  └──────────┘            │
└─────────────────────────────────────────────────────────────────────┘
```

---

## 21. Architectural Decisions

### 21.1 Decision 1: Entity Framework Core
- **Rationale:** Automatic Migrations, Lazy Loading, Strong Typed Queries
- **Alternatives Considered:** Dapper, ADO.NET
- **Decision:** EF Core لأنه يعطي Functionality جيدة مع Less Code

### 21.2 Decision 2: layered Architecture
- **Rationale:** شكل واضح في المسؤوليات، فصل الـ Logic عن الـ Presentation
- **Alternatives Considered:** Monolithic Approach
- **Decision:** Layered كويس لتطوير مستقبلي قوي

### 21.3 Decision 3: Service Layer Pattern
- **Rationale:** لا يجب أن نكتب كل الـ Logic في الـ Controllers
- **Alternatives Considered:** Business Logic inside Controllers
- **Decision:** Service Layer Pattern لأنه Clean & Maintainable

### 21.4 Decision 4: Unit of Work Pattern
- **Rationale:** بيضمن Transactions Atomic & Isolated
- **Alternatives Considered:** No Unit of Work
- **Decision:** Unit of Work ضروري للـ Complex Transactions

---

## 22. حالات الاستخدام الأساسية

### 22.1 Create Product
```
Controller → CreateViewModel → CreateService → InvoiceItem → Product (Db)
```

### 22.2 Create Sales Invoice
```
Controller → CreateSalesInvoiceDto → CreateSalesInvoiceService →
  - Create Invoice (Draft)
  - Add Items to Invoice
  - Deduct Stock
  - Update Store Safe (Cash)
  - Create Customer (إذا الجديد)
  - Finalize (إذا في الحالة الـ Finalized)
```

### 22.3 Create Purchase Invoice
```
Controller → CreatePurchaseInvoiceDto → CreatePurchaseInvoiceService →
  - Create Invoice (Draft)
  - Add Items to Invoice
  - Add Stock
  - Update Store Safe (Cash)
  - Create Supplier (إذا الجديد)
  - Finalize (إذا في الحالة الـ Finalized)
```

### 22.4 Process Credit Invoice Payment
```
Controller → ProcessPaymentViewModel → PaymentService →
  - Validate Invoice Exists
  - Validate Amount <= RemainingAmount
  - Update Invoice.PaidAmount
  - Update Invoice.RemainingAmount
  - Update Customer/Supplier
  - Update Store Safe
  - Create Payment Record
  - Set IsPendingPayment = false (إذا مش موجود عليهم شيء)
```

---

## 23. مفاهيم الكتابة الآمنة

### 23.1 SQL Injection Protection
- **هياك:** Parameterized Queries من خلال EF Core
- **Implementation:** `db.Invoices.Where(i => i.Id == id)`

### 23.2 Cross-Site Scripting (XSS) Protection
- **هياك:** Anti-Forgery Tokens
- **Implementation:** `@Html.AntiForgeryToken()` في POST forms

### 23.3 CSRF Protection
- **هياك:** Anti-Forgery Tokens
- **Implementation:** عند POST Operations

### 23.4 Data Validation
- **هياك:** Data Annotations
- **Implementation:** `[Required], [Range], [StringLength]` في DTOs

---

## 24. سياسات الـ Testing

### 24.1 Unit Testing
- **مكان:** `Tests/Unit/`
- **Framework:** xUnit
- **Coverage:** Minimum 70% للـ Domain Layer

### 24.2 Integration Testing
- **مكان:** `Tests/Integration/`
- **Framework:** Web Application Factory
- **Coverage:** Database Integration

---

## 25. Deployment Guidelines

### 25.1 Environment Configuration
- **Development:** `appsettings.Development.json`
- **Staging:** `appsettings.Staging.json`
- **Production:** `appsettings.Production.json`

### 25.2 Logging in Production
- **Level:** Error & Warning
- **Destination:** File + Cloud Storage

---

## 26. Code Structure Mapping

### 26.1 مثال فاتورة مبيعات
```
AlMuasasa.Application/Features/Invoices/SalesInvoice/
├── CreateSalesInvoiceDto.cs          # الداتا اللي بيجي من الـ Client
├── CreateSalesInvoiceCommand.cs      # الاستدعاء
├── CreateSalesInvoiceCommandHandler.cs  # الـ Logic
├── ISalesInvoiceService.cs           # الـ Interface
└── SalesInvoiceService.cs            # الـ Service

AlMuasasa.Web/Controllers/SalesInvoicesController.cs  # يديع الطلب للـ Handler
AlMuasasa.Web/Views/SalesInvoices/Create.cshtml      # الـ View
```

### 26.2 مثال Customer
```
AlMuasasa.Domain/Entities/Customer.cs
├── Properties: Name, PhoneNumber, Email, Address, CurrentDebt
├── Methods: ProcessPayment, AddDebt, UpdateOpeningDebt, UpdateFullInfo
├── Factory: Customer.Create()

AlMuasasa.Application/Features/Customers/
├── CustomerService.cs                 # الـ Service
├── CustomerMappingExtensions.cs       # DTOs & Entity conversion

AlMuasasa.Web/Controllers/CustomersController.cs
├── Customer-related Actions
├── AccountStatement Action
└── ProcessPayment Action
```

---

## 27. Critical Business Rules

### 27.1 Invoice Rules
- **Status Flow:** Draft → Finalized → Cancelled
- **Cannot Edit:** بعد Finalized (مش متأكدة الصورة، فيه Edit flow موجود)
- **Finalize:** ينقص المخزن لـ Sales ويجيب المال للـ Store Safe
- **Return:** العكس حسب نوع الـ Invoice الأصلية

### 27.2 Product Rules
- **Stock Deduction:** لما يفتح فاتورة مبيعات (Finalized)
- **Stock Addition:** لما يفتح فاتورة مشتريات (Finalized)
- **Stock Audit:** Stock Movements يتم المسح
- **Can Delete:** ما فيش Invoice مرتبطة بالمنتج

### 27.3 Payment Rules
- **Cash:** مال ييجي للـ Store Safe
- **Credit:** لا يرجع مال للـ Store Safe (حتى لو سدد بالكامل)
- **Remaining Amount:** المتبقي على الفاتورة = Total - PaidAmount
- **IsPendingPayment:** Boolean flag على Invoice

### 27.4 Customer/Supplier Rules
- **Add Debt:** Customer/Supplier أضفوا للـ CurrentDebt (الذيان معمولين بالتأثير في الـ API)
- **Process Payment:** Customer/Supplier يقللوا الـ CurrentDebt
- **Return Invoice:** Customer/Supplier يقللوا الـ CurrentDebt (إذا مرتجع على مبيعات)

---

## 28. Business Events

### 28.1 Triggering Events
- **Create Invoice:** InvoiceStatus = Draft
- **Finalize Invoice:** InvoiceStatus = Finalized (يؤثر في المخزن والخزنة)
- **Process Payment:** Update Invoice, Customer, Supplier
- **Delete Invoice:** InvoiceStatus = Cancelled

### 28.2 Chain of Events
```
Finalize Sales Invoice
→ Update Stock (Decrease)
→ Update Store Safe (Deposit)
→ Update Customer/Supplier
→ Update IsPendingPayment
→ Create Payment Record (إذا Credit)
```

---

## 29. مثال على Transaction Flow

### 29.1 Example: Create Finalized Sales Invoice (Cash)
```
1. Start Transaction
2. Create Invoice (Draft)
3. Add Items to Invoice
4. Deduct Stock from Products (Decrease)
5. Deposit Amount to Store Safe (Increase)
6. Create Payment Record (cash to customer)
7. Finalize Invoice (PaidAmount = Total)
8. Update IsPendingPayment = false
9. Commit Transaction
10. Return InvoiceId
```

### 29.2 Example: Finalize Sales Invoice (Credit - Partial Payment)
```
1. Start Transaction
2. Load Invoice (Draft)
3. Validate Items
4. Recalculate Totals
5. Update Invoice (Draft → Finalized, Update PaidAmount)
6. Deduct Stock from Products (Decrease)
7. Deposit Amount to Store Safe (Increase)
8. Create Payment Record (cash to customer)
9. Add Debt to Customer (Total - PaidAmount)
10. Set IsPendingPayment = true
11. Commit Transaction
12. Return InvoiceId
```

---

## 30. Security Architecture

### 30.1 Access Control
- **Authentication:** Optional (النظام قيد التطوير)
- **Authorization:** Role-Based (لو تم تطويره)
- **Permission Matrix:** يمكن التمديد لاحقاً

### 30.2 Data Privacy
- **PII Protection:** PhoneNumber, Email, Addresses (مش محميين حالياً)

### 30.3 Audit Trail
- **Created By:** من خلال `CreatedAt` في BaseEntity
- **Updated By:** من خلال `UpdatedAt` في BaseEntity
- **Deleted Records:** يبقى deactivated بطريقة Soft Delete

---

## 31. Performance Considerations

### 31.1 Query Optimization
- **N+1 Problem:** استخدام `Include` و `Select`
- **Lazy Loading:** Navigation Properties يخدمون لتأثير Performance
- **Projection:** استخدام `Select` للـ DTOs بدل الـ Entity

### 31.2 Database Indexing
- **Foreign Keys:** Index لكل ID
- **Composite Indexes:** (CustomerId, IsActive) في Queries متكررة
- **Search Fields:** على Invoice, Payment

### 31.3 Caching Strategy
- **In-Memory:** لـ Store Settings, Categories (لما بتتغير نادرة)
- **No Cache:** للـ Transactions (دقيقة جداً)

---

## 32. قواعد الكتابة (Coding Standards)

### 32.1 Naming Conventions
- **Class Names:** PascalCase (مثال: `CustomerService`)
- **Method Names:** camelCase (مثال: `GetAllAsync`)
- **Variable Names:** camelCase (مثال: `userId`, `productName`)
- **Constants:** UPPER_CASE (مثال: `MAX_RETRY_COUNT`)
- **Interfaces:** I prefix + PascalCase (مثال: `ICustomerService`)

### 32.2 Code Organization
- **Feature-Based:** كل Feature في مجلد منفصل
- **Single Responsibility:** كل Class فيه مسؤولية واحدة
- **Don't Repeat Yourself (DRY):** استخدام Extension Methods, Helper Classes

### 32.3 Commenting
- **XML Comments:** على Classes, Methods (للتوليد Documentation)
- **Inline Comments:** للأكواد المعقدة
- **Don't Comment Obvious Code:** اكتب Code واضح

---

## 33. معمارية الـ Pagination

### 33.1 Pagination Type
- **Offset/Limit Pagination:** للـ Lists الكبيرة
- **SQL Implementation:**
  ```sql
  SELECT * FROM Invoices
  ORDER BY CreatedAt DESC
  OFFSET 20 ROWS FETCH NEXT 20 ROWS ONLY
  ```

### 33.2 Default Values
- **PageSize Default:** 20 Records per Page
- **PageNumber Default:** 1

---

## 34. Error Handling Strategy

### 34.1 Exception Types
- **InvalidOperationException:** للـ Logic Errors
- **ArgumentException:** للـ Invalid Arguments
- **KeyNotFoundException:** للـ Not Found Entities
- **Exception General:** للـ General Errors

### 34.2 Error Response Format
```json
{
    "success": false,
    "message": "السبب بالتفصيل",
    "errors": ["قائمة الأخطاء", "لو موجودة"]
}
```

---

## 35. حالات الاستخدام المتقدمة

### 35.1 Multi-Store Support (ممكن إضافته لاحقاً)
- StoreSettings تشمل:
  - StoreId (لو تعدد)
  - CashierName
  - StorePhone
  - StoreAddress
  - Invoice Print Format

### 35.2 Return Invoice Flow
```
1. Load Parent Invoice (Sales/Purchase)
2. Validate Return Quantities
3. Validate Stock Availability
4. Create Return Invoice (Draft)
5. Adjust Stock:
   - Sales Return: Add Stock (إرجاع بضاعة للمخزن)
   - Purchase Return: Decrease Stock (نقص بضاعة من المخزن)
6. Set PaymentType = Cash, Status = Finalized, PaidAmount = 0
7. Update Parent Invoice UpdateReturnStatus (Fully/Partially)
8. Create Payment Record (نقدية للعميل/المورد)
```

### 35.3 Advanced Reporting
- Group by Customer/Supplier
- Month-over-Month Comparison
- Top Products by Sales
- Expenses vs. Revenue

---

## 36. Database Relationships Summary

### 36.1 Relationships
- **Invoice → Customer:** One-to-One (Nullable)
- **Invoice → Supplier:** One-to-One (Nullable)
- **Invoice → InvoiceItem:** One-to-Many
- **Invoice → Payment:** One-to-Many
- **Invoice → StockMovement:** One-to-Many

### 36.2 Cascading Rules
- **Cascade Delete:** لا يوجد Cascade Delete لأنه Unsafe
- **Soft Delete:** IsActive = false

---

## 37. System Capabilities

### 37.1 Invoicing System
- Sales Invoices (نقدية وآجلة)
- Purchase Invoices (نقدية وآجلة)
- Return Invoices (من المبيعات والمشتريات)

### 37.2 Inventory Management
- Stock Tracking (Stock Movements)
- Low Stock Alerts
- Category-Based Organization

### 37.3 Financial System
- Customer/Supplier Debt Management
- Payment Processing (Cash/Credit)
- Store Safe Management

### 37.4 Employee Management
- Employee Directory
- Attendance Records
- Daily Wage Processing

---

## 38. Future Technical Enhancements

### 38.1 Short-term
- **Authentication System:** للاستخدامات الحقيقية
- **Search Functionality:** متقدمة للفواتير والمنتجات
- **Validation System:** Fluent Validation متقدم

### 38.2 Medium-term
- **Audit Logs:** الـ History والـ Changes
- **Notification System:** للمستخدمين (Email/SMS)
- **Export Options:** Excel/CSV

### 38.3 Long-term
- **Mobile App:** (React Native أو Flutter)
- **API Gateway:** للـ Microservices
- **Cloud Database:** PostgreSQL أو Mongo (بديل)

---

## 39. Conclusion

**AlMuasasa** هو نظام متكامل لمعرض أدوات صحية بمعمارية قوية وClean Architecture. النظام يعتمد على **ASP.NET Core 8.0** و **Entity Framework Core 8.0** مع **Unit of Work Pattern** و **Service Layer Pattern** لتوفير **High Maintainability** و **Scalability**.

النظام يدعم الفواتير (Sales, Purchase, Return)، إدارة المخزن، إدارة الموردين والعملاء، وبإمكانيات للتوسع لاحقاً. جميع الـ Business Rules مبنية بشكل صحيح لضمان **Data Integrity** و **Consistency**.

الـ Infrastructure بيسمح بتطوير `Migrations` تلقائياً، مما يسهل عملية **Versioning** و **Deployment**. يعتمد النظام على **SQL Server 2022** كـ Database مع **Three-Tier Architecture** للتطوير المستقبلي.

**القيم الأساسية:**
1. **Reliability:** النظام يعمل بضمان
2. **Maintainability:** الكود قابل للصيانة والتمديد
3. **Scalability:** النظام يمكن أن يتوسع مع التطوير
4. **Security:** يتم التفاعل آمناً مع البيانات
5. **Performance:** Queries مستفيدة من Indexes و Pagination

---

**المؤلف:** Developed by Development Team
**التاريخ:** May 2026
**الإصدار:** 1.0.0