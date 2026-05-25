# Requirements Document

## Introduction

This feature adds a secure authentication system with role-based access control to the **Rizq** retail/POS desktop application (WPF/.NET 10). The system introduces a login screen that gates access to the application, two user roles (Admin and Cashier) with distinct navigation permissions, PBKDF2-based password hashing using the built-in `Rfc2898DeriveBytes` class, automatic seeding of a default admin account on first startup, and a session context that drives UI visibility throughout the application lifetime.

## Glossary

- **Rizq**: The WPF/C# retail and POS management desktop application being developed.
- **Authentication_System**: The subsystem responsible for verifying user identity at login and maintaining session state.
- **Login_Window**: The WPF window presented to the user before the main application window, used to collect and validate credentials.
- **Session_Context**: A thread-safe, application-scoped object that holds the currently authenticated user's identity and role for the duration of a session.
- **Password_Hasher**: The helper class that uses `Rfc2898DeriveBytes` (PBKDF2/SHA-256) to hash and verify passwords without external NuGet packages.
- **User_Service**: The service layer component responsible for user CRUD operations, authentication logic, and default admin seeding.
- **Role**: A string property on the `User` entity that determines access level. Valid values are `Admin` and `Cashier`. Default value is `Cashier`.
- **Admin**: The privileged role with full access to all application features, settings, logs, and user management.
- **Cashier**: The restricted role with access limited to sales, products, and customer details. Cannot access logs, system settings, categories, units, or supplier financial statements.
- **Nav_Rail**: The WPF navigation sidebar in `MainWindow` that contains buttons for navigating between application sections.
- **Default_Admin**: The auto-seeded administrator account created when the `Users` table is empty on first startup (username: `admin`, password: `admin123`, full name: `مدير النظام`).
- **PBKDF2**: Password-Based Key Derivation Function 2 — the cryptographic algorithm used for password hashing via `Rfc2898DeriveBytes`.

---

## Requirements

### Requirement 1: Password Hashing and Verification

**User Story:** As a system administrator, I want passwords to be stored as secure cryptographic hashes, so that plaintext passwords are never persisted in the database and user credentials remain protected if the database is compromised.

#### Acceptance Criteria

1. THE `Password_Hasher` SHALL hash passwords using `Rfc2898DeriveBytes` with SHA-256, a randomly generated 16-byte salt, a minimum of 100,000 iterations, and a 32-byte derived key length.
2. THE `Password_Hasher` SHALL store the salt and the derived key together in a single Base64-encoded string in the format `<base64-salt>:<base64-derivedKey>` suitable for persistence in the `PasswordHash` column.
3. WHEN a plaintext password and a stored hash are provided, THE `Password_Hasher` SHALL return `true` if the password matches the hash and `false` otherwise.
4. THE `Password_Hasher` SHALL satisfy the round-trip property: for any valid plaintext password, hashing the password and then verifying the result against that same plaintext SHALL return `true`.
5. WHEN two calls to the hash function are made with the same plaintext password, THE `Password_Hasher` SHALL produce two different hash strings due to distinct random salts (non-determinism property).
6. IF a null or empty string is provided as the password to hash, THEN THE `Password_Hasher` SHALL throw an `ArgumentException`.
7. IF a null or empty string is provided as the password to verify, THEN THE `Password_Hasher` SHALL return `false` without throwing.
8. IF the stored hash string is malformed or does not conform to the `<base64-salt>:<base64-derivedKey>` format, THEN THE `Password_Hasher` SHALL return `false` without throwing.

---

### Requirement 2: Default Admin Account Seeding

**User Story:** As a first-time installer, I want a default admin account to be created automatically, so that I can log in immediately after installation without manual database setup.

#### Acceptance Criteria

1. WHEN the application starts and the `Users` table contains zero records, THE `User_Service` SHALL create a default user with username `admin`, full name `مدير النظام`, role `Admin`, and a hashed form of the password `admin123`.
2. WHEN the application starts and the `Users` table contains one or more records, THE `User_Service` SHALL NOT create any additional default users.
3. THE `User_Service` SHALL complete the seeding operation within the application startup sequence before the `Login_Window` is displayed.
4. WHEN seeding fails due to a database error, THE `User_Service` SHALL propagate the exception so the application startup can handle it gracefully.

---

### Requirement 3: User Authentication

**User Story:** As a user of the Rizq system, I want to log in with my username and password, so that only authorized personnel can access the application.

#### Acceptance Criteria

1. WHEN a username and password are submitted, THE `User_Service` SHALL look up the user by username using a case-insensitive, whitespace-trimmed comparison and verify the password using the `Password_Hasher`.
2. WHEN authentication succeeds, THE `User_Service` SHALL return the authenticated `User` entity wrapped in a successful `Result<User>`.
3. IF the username does not exist in the database, THEN THE `User_Service` SHALL return a failed `Result<User>` to indicate authentication failure.
4. IF the password does not match the stored hash, THEN THE `User_Service` SHALL return a failed `Result<User>` to indicate authentication failure.
5. IF the user account has `IsActive` set to `false`, THEN THE `User_Service` SHALL return a failed `Result<User>` and SHALL NOT grant access regardless of password correctness.
6. THE `User_Service` SHALL expose authentication via an `AuthenticateAsync(string username, string password)` method returning `Task<Result<User>>`.
7. IF the username or password argument is null or empty, THEN THE `User_Service` SHALL return a failed `Result<User>` immediately without performing a database lookup.
8. IF a database or infrastructure exception occurs during authentication, THEN THE `User_Service` SHALL propagate the exception to the caller.

---

### Requirement 4: Login Window UI

**User Story:** As a user, I want a polished, RTL-compatible login screen, so that I can enter my credentials comfortably in the Arabic-language interface before accessing the application.

#### Acceptance Criteria

1. THE `Login_Window` SHALL be displayed as the first window when the application starts, before `MainWindow` is shown.
2. THE `Login_Window` SHALL render all text with right-to-left flow direction and use the Tajawal font family for all visible text elements.
3. THE `Login_Window` SHALL contain a username input field, a password input field (masked), and a login button.
4. WHEN the login button is clicked and the username or password field is empty, THE `Login_Window` SHALL display an inline validation error message adjacent to the offending field without submitting credentials to the service; the error message SHALL be cleared when the user modifies the content of that field.
5. WHEN the login button is clicked with non-empty credentials, THE `Login_Window` SHALL display a loading indicator and disable the login button for the duration of the authentication call.
6. WHEN authentication returns a failed result, THE `Login_Window` SHALL hide the loading indicator, display an error message indicating invalid credentials, and re-enable the login button.
7. WHEN authentication succeeds, THE `Login_Window` SHALL store the authenticated user in `Session_Context`, open `MainWindow`, and close itself.
8. IF an unhandled exception occurs during the authentication call, THEN THE `Login_Window` SHALL hide the loading indicator, display a visible error message indicating a system error has occurred, and re-enable the login button.

---

### Requirement 5: Session Context

**User Story:** As a developer, I want a centralized session object, so that any part of the application can reliably read the current user's identity and role without passing user objects through every layer.

#### Acceptance Criteria

1. THE `Session_Context` SHALL expose a static or singleton `CurrentUser` property of type `User?` that is initialized to `null` at application startup and holds the authenticated `User` entity for the duration of the authenticated session.
2. WHEN a user successfully authenticates, THE `Session_Context` SHALL have `CurrentUser` set to the authenticated `User` entity before `MainWindow` is opened.
3. IF authentication fails, THEN THE `Session_Context` SHALL leave `CurrentUser` unchanged.
4. WHEN the user explicitly performs a logout action, THE `Session_Context` SHALL set `CurrentUser` to `null`.
5. THE `Session_Context` SHALL be accessible from any layer of the application without requiring dependency injection.

---

### Requirement 6: Role-Based Navigation Restrictions

**User Story:** As a system administrator, I want Cashier accounts to be restricted from accessing sensitive areas of the application, so that operational staff cannot view or modify financial reports, system settings, or audit logs.

#### Acceptance Criteria

1. WHEN `MainWindow` loads, IF `Session_Context.CurrentUser.Role` is `Cashier`, THEN THE `Nav_Rail` SHALL hide the navigation buttons for: Settings, Logs, Categories, Units of Measure, and Supplier Financial Statements.
2. WHEN `MainWindow` loads, IF `Session_Context.CurrentUser.Role` is `Admin`, THEN THE `Nav_Rail` SHALL display all navigation buttons without restriction.
3. WHEN `MainWindow` loads, IF `Session_Context.CurrentUser` is `null` or the `Role` value is not a recognized value (`Admin` or `Cashier`), THEN THE `Nav_Rail` SHALL apply the most restrictive state (hide all restricted buttons) as a security-by-default measure.
4. THE `MainWindow` SHALL evaluate role-based visibility once at load time using the value in `Session_Context.CurrentUser`.
5. WHILE a `Cashier` session is active, IF the user attempts to navigate programmatically to a restricted section, THEN THE `MainWindow` SHALL cancel the navigation and keep the current view unchanged.

---

### Requirement 7: Logout

**User Story:** As a user, I want a logout button in the main window, so that I can end my session and allow another user to log in on the same machine.

#### Acceptance Criteria

1. THE `MainWindow` SHALL display a logout button that is enabled and interactable for all authenticated users regardless of role.
2. WHEN the logout button is clicked, THE `MainWindow` SHALL, in order: (1) set `Session_Context.CurrentUser` to `null`, (2) open a new instance of `Login_Window`, and (3) close `MainWindow`.
3. WHEN `Login_Window` is re-opened after logout, the username field and the password field SHALL contain no text.
4. IF `Session_Context.CurrentUser` is `null` when `MainWindow` loads, THEN the logout button SHALL NOT be accessible to the user.

---

### Requirement 8: User Management Service Interface

**User Story:** As a developer, I want a well-defined service interface for user operations, so that the UI layer depends on an abstraction and the implementation can be tested or replaced independently.

#### Acceptance Criteria

1. THE `IUserService` interface SHALL declare the following methods: `AuthenticateAsync(string username, string password)` returning `Task<Result<User>>`, `CreateAsync(User user, string plainPassword)` returning `Task<Result<User>>`, `SeedDefaultAdminAsync()` returning `Task<Result>`, `GetAllAsync()` returning `Task<Result<List<User>>>`, and `ChangePasswordAsync(int userId, string oldPassword, string newPassword)` returning `Task<Result>`.
2. THE `UserService` implementation SHALL be registered in the application's dependency injection container with a scoped lifetime.
3. WHEN `CreateAsync` is called, THE `User_Service` SHALL hash the provided plaintext password using `Password_Hasher` before persisting the `User` entity.
4. WHEN `ChangePasswordAsync` is called, THE `User_Service` SHALL hash the new plaintext password and update the `PasswordHash` field of the specified user in the database.
5. IF `CreateAsync` is called with a username that already exists, THEN THE `User_Service` SHALL return a failed `Result<User>` with a descriptive message.
6. IF `ChangePasswordAsync` is called with an incorrect `oldPassword`, THEN THE `User_Service` SHALL return a failed `Result` without modifying the stored password hash.
7. IF `ChangePasswordAsync` is called with a `userId` that does not exist, THEN THE `User_Service` SHALL return a failed `Result` with a descriptive message.

---

### Requirement 9: Domain Model and Persistence

**User Story:** As a developer, I want the `User` entity and its EF Core configuration to correctly represent the role field, so that role data is persisted and retrieved reliably from the database.

#### Acceptance Criteria

1. THE `User` entity SHALL have a `Role` property of type `string` with a default value of `Cashier`.
2. THE `UserConfiguration` SHALL map the `Role` property with a NOT NULL constraint at the database level, a maximum length of 50 characters, and a database default value of `Cashier`.
3. WHEN a `User` is retrieved from the database where the `Role` column value is `NULL`, THE `User` entity SHALL have `Role` equal to `Cashier`.
4. THE `UserConfiguration` SHALL enforce a unique index on the `Username` column to prevent duplicate usernames at the database level.
5. THE `Role` property SHALL only accept the values `Admin` or `Cashier`; any other value SHALL be treated as invalid and SHALL NOT be persisted to the database.
