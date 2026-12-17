-- Run against the 'postgres' maintenance database to create the application database.
-- Usage: psql -h localhost -p 5432 -U postgres -f 01_create_database.sql

SELECT 'CREATE DATABASE loan_management_db'
WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = 'loan_management_db')\gexec
