# Changelog
All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.1]
### Fixed
- `NotIn` for numeric, date, `Guid` and enum filters now excludes every listed value; with two or more values it previously excluded nothing.
- `In` and `NotIn` for enum filters no longer throw `InvalidCastException` when executed through Npgsql.
- A cloned query can replace its SELECT clause, so `SelectCount()` followed by `Clone().SelectAll()` no longer throws.
- `Clone()` of a count query keeps pagination forbidden.
- `SelectCount()` ignores pagination applied earlier, so the count no longer contains `LIMIT/OFFSET`.

## [1.0.0] - 2025-08-16
### Added
- Initial release
