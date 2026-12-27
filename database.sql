-- SafeVault user profile schema
-- Demonstration data is fictional and is inserted by the application using
-- parameterized statements after this schema is applied.

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS UserProfiles (
    UserId INTEGER PRIMARY KEY AUTOINCREMENT,
    Username TEXT NOT NULL COLLATE NOCASE,
    Email TEXT NOT NULL,
    CONSTRAINT UQ_UserProfiles_Username UNIQUE (Username),
    CONSTRAINT CK_UserProfiles_Username_Length CHECK (length(Username) BETWEEN 3 AND 32),
    CONSTRAINT CK_UserProfiles_Email_Length CHECK (length(Email) BETWEEN 3 AND 254)
);

CREATE UNIQUE INDEX IF NOT EXISTS IX_UserProfiles_Username
    ON UserProfiles (Username COLLATE NOCASE);
