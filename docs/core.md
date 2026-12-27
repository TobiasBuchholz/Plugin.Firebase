# Core

Plugin.Firebase.Core provides the shared Firebase initialization layer used by the feature packages. Feature packages bring in Core as a dependency. Apps can also reference Core directly to make their initialization dependency explicit.

## Installation

### NuGet

[![NuGet](https://img.shields.io/nuget/v/Plugin.Firebase.Core.svg?maxAge=86400&style=flat)](https://www.nuget.org/packages/Plugin.Firebase.Core/)

> Install-Package Plugin.Firebase.Core

## Setup

Follow the repository's [basic setup instructions](https://github.com/TobiasBuchholz/Plugin.Firebase/blob/development/README.md#basic-setup). Core supplies the platform-specific `CrossFirebase.Initialize(...)` entry points and coordinates initialization hooks used by the feature packages.

Core supports .NET 10 and .NET 11, including Android and iOS. MAUI apps should use the matching .NET MAUI version. Compatible non-MAUI mobile apps can also use Core.

## Release notes

- Next
  - Target .NET 10 and .NET 11.
  - Require Firebase iOS bindings 12.19.3 or later. The minimum OS versions are iOS 15 and Android API 23 (.NET 10) or API 24 (.NET 11).
  - Make the `TryGetDefaultApp` out parameter nullable when no default Android Firebase app exists.
