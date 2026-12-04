# Asnaf Backend Architecture & Engineering Rules

These architectural and coding standards are mandatory for all code additions, refactorings, and reviews inside `/home/victus/Projects/asnaf-backend`.

## 1. Strict Single Type Per File (One Class / Interface Per File)
- Every `class`, `interface`, `record`, `enum`, or `struct` MUST reside in its own dedicated `.cs` file.
- The filename MUST match the exact type name (e.g., `UnionDTO.cs` for `UnionDTO`, `IUnionIdentityService.cs` for `IUnionIdentityService`).
- Never group multiple Commands, Queries, Notifications, DTOs, Enums, or Helper classes inside a single `.cs` file.

## 2. General Utilities Must Live in Shared Packages
- Any helper, extension method, validator, or normalizer with general/cross-cutting utility (such as digit normalization, Persian text sanitization, national code validation, phone/mobile formatting, or JWT claims extraction) MUST be implemented in `Cloudland.APM.ShareObjects` (or `Cloudland.APM.Utils` for calendar/framework utilities).
- Never duplicate validation or normalization logic inside microservice handlers, controllers, or domain models; always reuse the Shared helpers and extensions.

## 3. Absolute Prohibition of Direct DbContext Injection (Strict `IRepository<T>` & `IUnitOfWork`)
- In NO controller, CQRS handler, service, or business class may `DbContext` (e.g. `APMDBContext`) be directly injected or referenced.
- All database operations, queries, and mutations MUST strictly execute via `IRepository<T>` and `IUnitOfWork` (using `EntityFrameworkCore.Data.UnitOfWork` following the pattern in `APM.AppManagement/CQRS/Handlers`).
- Multi-entity transactions within a single command handler must be coordinated via `unitOfWork.SaveChangesAsync` and `unitOfWork.BeginTransactionAsync`.

## 4. Exclusive User Management in Authentication Microservice via FusionAuth
- All user creation, updating, deleting, searching, password management, and registration MUST strictly reside in `Cloudland.APM.Microservices.Authentication` using `IFusionAuthAsyncClient` / `IUserManagementService`.
- No other microservice (such as `AppManagement` or `Asnaf`) may contain user management endpoints or direct FusionAuth account modifications.

## 5. Dynamic Roles from FusionAuth (Zero Hardcoding of Roles/Rules)
- System roles, role titles, and permissions MUST NOT be hardcoded as string literals, enums, or switch-cases in application code.
- Roles and their metadata (Persian titles and descriptions) must be dynamically fetched from FusionAuth application roles via the Authentication microservice (`GET /api/v1/Auth/Roles`) and cached efficiently.

## 6. Strict Microservice Boundary & Domain Separation
- Base APM platform microservices (`Cloudland.APM.Microservices.AppManagement`, `Authentication`, `AppPermissionManagement`, `Storage`) only handle base infrastructure tables and MUST NEVER contain Asnaf business domain entities.
- All Asnaf business domain tables, role-specific profile entities (`BaseProfile`, `UserUnion`, `UserInspector`, `UserRoom`, `UserAdmin`), shops, missions, and unions MUST be managed exclusively inside `Cloudland.Asnaf.*`.

## 7. Centralized Constant Management in AppManagement & Route Standard
- All hierarchical constants, classification trees, and lookup codes MUST be managed strictly by `Cloudland.APM.Microservices.AppManagement`.
- Duplicate constant tables, lookup controllers, or redundant handlers in `Cloudland.Asnaf.Microservice` are strictly forbidden. All components and frontend stores must consume `/Constant/...` standard routes.

## 8. Comprehensive DTO Validation via FluentValidation
- All input DTOs and CQRS Commands MUST be validated using FluentValidation (`AbstractValidator<T>`).
- Validators must be auto-registered into the DI container via `services.AddValidatorsFromAssembly`.
- Do not rely on DataAnnotations for business or input validation logic.

## 9. Isolated Per-Microservice `.env` Files
- A monolithic shared `.env` in the repository root is prohibited.
- Each microservice MUST have its own independent `.env` file in its project folder containing only the variables relevant to its own runtime.
- `EnvLoader` must load configuration strictly from the microservice's local directory without traversing up the repository tree.

## 10. Workspace Safety Constraint
- Never modify, touch, commit, or alter `/home/victus/Projects/Asnaf` under any circumstances.
