-- PlantCare Database Initialization Script
-- Creates single database with 3 schemas: iam, ai, core

-- Create database (this is run by postgres image automatically)
-- The database name is derived from POSTGRES_DB or defaults to postgres

-- Create schemas
CREATE SCHEMA IF NOT EXISTS iam;
CREATE SCHEMA IF NOT EXISTS ai;
CREATE SCHEMA IF NOT EXISTS core;

-- Grant permissions
GRANT ALL ON SCHEMA iam TO postgres;
GRANT ALL ON SCHEMA ai TO postgres;
GRANT ALL ON SCHEMA core TO postgres;

-- Create extensions if needed
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
