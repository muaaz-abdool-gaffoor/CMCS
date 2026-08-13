# CMCS — Contract Monthly Claim System

CMCS is a role-based web application for processing monthly payment claims submitted by 
contract lecturers, with separate access levels for Lecturers, Coordinators, Managers, 
and HR personnel.

## Overview

The core challenge this system solves is access control — different users need to see and 
do fundamentally different things, and the wrong user accessing the wrong data is a real 
problem in a payroll-adjacent system. ASP.NET Core Identity was used to handle this cleanly, 
with each role locked to its own set of permitted operations. Document security was treated 
seriously as well — any files uploaded to the system are encrypted with AES-256 before 
storage, protecting sensitive claim-related documents at rest.

## My Role

Backend and security developer — focused on role-based access control, authentication and 
authorisation, document encryption, and business logic testing.

## Features

- Multi-role access control (Lecturer, Coordinator, Manager, HR)
- Claim submission and multi-stage approval workflow
- AES-256 encryption for all uploaded documents
- Role-restricted views and operations enforced at the application level
- Backend business logic covered by MSTest unit tests

## Tech Stack

C# · ASP.NET Core · ASP.NET Core Identity · Entity Framework Core · SQL Server · 
AES-256 · MSTest
