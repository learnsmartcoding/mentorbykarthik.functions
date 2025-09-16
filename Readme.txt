--Enable Change Tracking at the Database Level
ALTER DATABASE MentorByKarthik
SET CHANGE_TRACKING = ON
(CHANGE_RETENTION = 2 DAYS, AUTO_CLEANUP = ON);


--Enable Change Tracking on the Specific Table
ALTER TABLE dbo.MentoringSlotRequest
ENABLE CHANGE_TRACKING
WITH (TRACK_COLUMNS_UPDATED = ON);


--Verify That It’s Enabled
SELECT *, is_track_columns_updated_on 
FROM sys.change_tracking_tables;

4️⃣ Why This Happens
Azure Functions SQL Trigger works by reading SQL Change Tracking information to detect inserts, updates, and deletes. If it’s not turned on, the trigger simply can’t listen for changes — hence the error you’re seeing.