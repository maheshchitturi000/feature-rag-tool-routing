# Database

This folder holds everything needed to create or update the application database. The scripts can be run again safely.

1. Run the schema script.
2. Run every script in the `StoredProcedures` folder.

After changing the embedding model, chunking, or text extraction, run the script in the `Maintenance` folder to index every document again.

Keep all database changes in this folder.
