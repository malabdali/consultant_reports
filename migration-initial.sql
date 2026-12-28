CREATE TABLE IF NOT EXISTS `rp_migrations_history` (
    `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
    `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_rp_migrations_history` PRIMARY KEY (`MigrationId`)
) CHARACTER SET=utf8mb4;

START TRANSACTION;
CREATE TABLE `rp_audit_logs` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `UserId` longtext CHARACTER SET utf8mb4 NULL,
    `UserName` varchar(256) CHARACTER SET utf8mb4 NOT NULL,
    `Action` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
    `EntityType` varchar(50) CHARACTER SET utf8mb4 NULL,
    `EntityId` varchar(50) CHARACTER SET utf8mb4 NULL,
    `Details` varchar(2000) CHARACTER SET utf8mb4 NULL,
    `IpAddress` varchar(45) CHARACTER SET utf8mb4 NULL,
    `CreatedAt` datetime(6) NOT NULL,
    CONSTRAINT `PK_rp_audit_logs` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_categories` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Name` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `DisplayOrder` int NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    CONSTRAINT `PK_rp_categories` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_host_allowlist` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Host` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `AddedById` longtext CHARACTER SET utf8mb4 NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    CONSTRAINT `PK_rp_host_allowlist` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_roles` (
    `Id` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `Name` varchar(256) CHARACTER SET utf8mb4 NULL,
    `NormalizedName` varchar(256) CHARACTER SET utf8mb4 NULL,
    `ConcurrencyStamp` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_rp_roles` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_users` (
    `Id` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `FullName` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
    `IsActive` tinyint(1) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UserName` varchar(256) CHARACTER SET utf8mb4 NULL,
    `NormalizedUserName` varchar(256) CHARACTER SET utf8mb4 NULL,
    `Email` varchar(256) CHARACTER SET utf8mb4 NULL,
    `NormalizedEmail` varchar(256) CHARACTER SET utf8mb4 NULL,
    `EmailConfirmed` tinyint(1) NOT NULL,
    `PasswordHash` longtext CHARACTER SET utf8mb4 NULL,
    `SecurityStamp` longtext CHARACTER SET utf8mb4 NULL,
    `ConcurrencyStamp` longtext CHARACTER SET utf8mb4 NULL,
    `PhoneNumber` longtext CHARACTER SET utf8mb4 NULL,
    `PhoneNumberConfirmed` tinyint(1) NOT NULL,
    `TwoFactorEnabled` tinyint(1) NOT NULL,
    `LockoutEnd` datetime(6) NULL,
    `LockoutEnabled` tinyint(1) NOT NULL,
    `AccessFailedCount` int NOT NULL,
    CONSTRAINT `PK_rp_users` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_role_claims` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `RoleId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `ClaimType` longtext CHARACTER SET utf8mb4 NULL,
    `ClaimValue` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_rp_role_claims` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_rp_role_claims_rp_roles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `rp_roles` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_titles` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Name` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
    `Description` varchar(2000) CHARACTER SET utf8mb4 NULL,
    `CategoryId` int NULL,
    `Type` int NOT NULL,
    `Url` varchar(2048) CHARACTER SET utf8mb4 NULL,
    `IframeBlocked` tinyint(1) NOT NULL,
    `IframeCheckDetail` varchar(500) CHARACTER SET utf8mb4 NULL,
    `Visibility` int NOT NULL,
    `OwnerId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    CONSTRAINT `PK_rp_titles` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_rp_titles_rp_categories_CategoryId` FOREIGN KEY (`CategoryId`) REFERENCES `rp_categories` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_rp_titles_rp_users_OwnerId` FOREIGN KEY (`OwnerId`) REFERENCES `rp_users` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_user_claims` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `ClaimType` longtext CHARACTER SET utf8mb4 NULL,
    `ClaimValue` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_rp_user_claims` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_rp_user_claims_rp_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `rp_users` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_user_logins` (
    `LoginProvider` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `ProviderKey` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `ProviderDisplayName` longtext CHARACTER SET utf8mb4 NULL,
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_rp_user_logins` PRIMARY KEY (`LoginProvider`, `ProviderKey`),
    CONSTRAINT `FK_rp_user_logins_rp_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `rp_users` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_user_roles` (
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `RoleId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_rp_user_roles` PRIMARY KEY (`UserId`, `RoleId`),
    CONSTRAINT `FK_rp_user_roles_rp_roles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `rp_roles` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_rp_user_roles_rp_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `rp_users` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_user_tokens` (
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `LoginProvider` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `Name` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `Value` longtext CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_rp_user_tokens` PRIMARY KEY (`UserId`, `LoginProvider`, `Name`),
    CONSTRAINT `FK_rp_user_tokens_rp_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `rp_users` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_file_versions` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `TitleId` int NOT NULL,
    `StoredFileName` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `OriginalFileName` varchar(260) CHARACTER SET utf8mb4 NOT NULL,
    `ContentType` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `SizeBytes` bigint NOT NULL,
    `VersionNumber` int NOT NULL,
    `IsCurrent` tinyint(1) NOT NULL,
    `UploadedById` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    `UploadedAt` datetime(6) NOT NULL,
    CONSTRAINT `PK_rp_file_versions` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_rp_file_versions_rp_titles_TitleId` FOREIGN KEY (`TitleId`) REFERENCES `rp_titles` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_rp_file_versions_rp_users_UploadedById` FOREIGN KEY (`UploadedById`) REFERENCES `rp_users` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `rp_title_shares` (
    `TitleId` int NOT NULL,
    `UserId` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_rp_title_shares` PRIMARY KEY (`TitleId`, `UserId`),
    CONSTRAINT `FK_rp_title_shares_rp_titles_TitleId` FOREIGN KEY (`TitleId`) REFERENCES `rp_titles` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_rp_title_shares_rp_users_UserId` FOREIGN KEY (`UserId`) REFERENCES `rp_users` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE INDEX `IX_rp_audit_logs_CreatedAt` ON `rp_audit_logs` (`CreatedAt`);

CREATE UNIQUE INDEX `IX_rp_categories_Name` ON `rp_categories` (`Name`);

CREATE INDEX `IX_rp_file_versions_TitleId_IsCurrent` ON `rp_file_versions` (`TitleId`, `IsCurrent`);

CREATE INDEX `IX_rp_file_versions_UploadedById` ON `rp_file_versions` (`UploadedById`);

CREATE UNIQUE INDEX `IX_rp_host_allowlist_Host` ON `rp_host_allowlist` (`Host`);

CREATE INDEX `IX_rp_role_claims_RoleId` ON `rp_role_claims` (`RoleId`);

CREATE UNIQUE INDEX `RoleNameIndex` ON `rp_roles` (`NormalizedName`);

CREATE INDEX `IX_rp_title_shares_UserId` ON `rp_title_shares` (`UserId`);

CREATE INDEX `IX_rp_titles_CategoryId` ON `rp_titles` (`CategoryId`);

CREATE INDEX `IX_rp_titles_OwnerId` ON `rp_titles` (`OwnerId`);

CREATE INDEX `IX_rp_user_claims_UserId` ON `rp_user_claims` (`UserId`);

CREATE INDEX `IX_rp_user_logins_UserId` ON `rp_user_logins` (`UserId`);

CREATE INDEX `IX_rp_user_roles_RoleId` ON `rp_user_roles` (`RoleId`);

CREATE INDEX `EmailIndex` ON `rp_users` (`NormalizedEmail`);

CREATE UNIQUE INDEX `UserNameIndex` ON `rp_users` (`NormalizedUserName`);

INSERT INTO `rp_migrations_history` (`MigrationId`, `ProductVersion`)
VALUES ('20261227083604_InitialCreate', '9.0.23');

COMMIT;

