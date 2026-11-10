-- SQL Script to Assign Admin Role to User 1008
-- This script adds the admin operation claim to user 1008

-- Step 1: Check if the 'admin' OperationClaim exists
SELECT Id, Name FROM OperationClaims WHERE Name = 'admin';

-- Step 2: Check current claims for user 1008
SELECT uoc.*, oc.Name as ClaimName 
FROM UserOperationClaims uoc
JOIN OperationClaims oc ON uoc.OperationClaimId = oc.Id
WHERE uoc.UserId = 1008;

-- Step 3: Insert the admin claim for user 1008 (if not already assigned)
-- WARNING: Make sure to replace <ADMIN_CLAIM_ID> with the actual ID from Step 1
INSERT INTO UserOperationClaims (UserId, OperationClaimId)
SELECT 1008, Id FROM OperationClaims 
WHERE Name = 'admin' 
AND NOT EXISTS (
	SELECT 1 FROM UserOperationClaims 
	WHERE UserId = 1008 AND OperationClaimId = (SELECT Id FROM OperationClaims WHERE Name = 'admin')
);

-- Step 4: Verify the assignment was successful
SELECT uoc.*, oc.Name as ClaimName 
FROM UserOperationClaims uoc
JOIN OperationClaims oc ON uoc.OperationClaimId = oc.Id
WHERE uoc.UserId = 1008;
