# Docker Gundam — encrypted recovery archive (2026-12-14)

Contains the PostgreSQL 16 volume snapshot, validated logical database dump,
private environment configuration and historical backend source. Source for the
current backend is in /Backend. This archive is encrypted to protect account data.

The recovery key is deliberately NOT in GitHub. Keep gundam_backup.key separately.
Without that key the archive cannot be recovered.

## Restore

1. Install Python and run `python -m pip install cryptography`.
2. Run `python restore_archive.py --key /path/to/gundam_backup.key --output ./recovered`.
3. Use the project's Backend Docker Compose configuration with PostgreSQL 16.
   Restore the logical dump into an empty database using `pg_restore --no-owner`.
   Recreate database role/password from the private environment configuration.
4. As an alternative, restore volume_snapshot/postgresql16_volume.tar.gz into an
   EMPTY named volume with all database containers stopped, preserving ownership.
   Use PostgreSQL 16 and the matching original configuration; never unpack over a
   running database. Do not combine physical and logical restore into one database.

Private environment files are historical snapshots: review/rotate credentials
before deploying. Local Docker cleanup does not delete Render Cloud databases.
