CREATE TABLE users (
	"Id" integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
	"Name" text NOT NULL,
	"PasswordHash" text NOT NULL,
	"Role" text NOT NULL CHECK ("Role" IN ('admin', 'operator', 'viewer')),
	"CreatedAt" timestamptz NOT NULL DEFAULT now()
);

-- "Admin" and "admin" are the same user
CREATE UNIQUE INDEX users_name ON users (lower("Name"));
