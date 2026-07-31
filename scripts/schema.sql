-- Mini Wallet Backend - Database Schema (SQLite)
-- This script can be used as an alternative to EF Core migrations.

CREATE TABLE IF NOT EXISTS "Wallets" (
    "Id" TEXT NOT NULL PRIMARY KEY,
    "Name" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "MobileNumber" TEXT NOT NULL,
    "Balance" DECIMAL(18,2) NOT NULL DEFAULT 0,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    "Version" INTEGER NOT NULL DEFAULT 0
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Wallets_Email" ON "Wallets" ("Email");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_Wallets_MobileNumber" ON "Wallets" ("MobileNumber");

CREATE TABLE IF NOT EXISTS "Transactions" (
    "Id" TEXT NOT NULL PRIMARY KEY,
    "WalletId" TEXT NOT NULL,
    "Type" INTEGER NOT NULL,
    "Amount" DECIMAL(18,2) NOT NULL,
    "BalanceBefore" DECIMAL(18,2) NOT NULL,
    "BalanceAfter" DECIMAL(18,2) NOT NULL,
    "ReferenceId" TEXT NOT NULL,
    "Status" INTEGER NOT NULL DEFAULT 0,
    "RelatedTransactionId" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Transactions_Wallets_WalletId" FOREIGN KEY ("WalletId") REFERENCES "Wallets" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Transactions_ReferenceId" ON "Transactions" ("ReferenceId");
CREATE INDEX IF NOT EXISTS "IX_Transactions_WalletId_CreatedAt" ON "Transactions" ("WalletId", "CreatedAt");
CREATE INDEX IF NOT EXISTS "IX_Transactions_WalletId_Type" ON "Transactions" ("WalletId", "Type");
