CREATE TABLE sessions (
	"TokenHash" bytea PRIMARY KEY,
	"UserId" integer NOT NULL REFERENCES users ON DELETE CASCADE,
	"CreatedAt" timestamptz NOT NULL DEFAULT now(),
	"ExpiresAt" timestamptz NOT NULL
);

CREATE INDEX sessions_user_id ON sessions ("UserId");
