BEGIN TRY
	BEGIN TRANSACTION

		DECLARE	@NotificationId	UNIQUEIDENTIFIER;
		DECLARE	@Date			DATE;
		DECLARE	@Reasons		VARCHAR(4000);
		DECLARE @CursorCount	INT;

		---------------------------------------------------------------------------
		-- OBJECTION
		---------------------------------------------------------------------------
		DECLARE	objectionCursor CURSOR LOCAL FAST_FORWARD FOR
		SELECT	NotificationId, [Date], Reasons
		FROM	[ImportNotification].[Objection];

		OPEN	objectionCursor;

		FETCH NEXT FROM objectionCursor INTO @NotificationId, @Date, @Reasons;

		SET	@CursorCount = 0;
		WHILE @@FETCH_STATUS = 0
		BEGIN
			SET @CursorCount = @CursorCount + 1;

			UPDATE	nd
			SET		nd.ObjectedDate = @Date,
					nd.ObjectionReason = @Reasons
			FROM	[ImportNotification].[NotificationDates] nd
			INNER JOIN
					[ImportNotification].[NotificationAssessment] na
				ON	na.Id = nd.NotificationAssessmentId
			WHERE	na.NotificationApplicationId = @NotificationId;

			FETCH NEXT FROM objectionCursor INTO @NotificationId, @Date, @Reasons;
		END
		PRINT CONCAT('objectionCursor updated ', @CursorCount, ' rows');

		PRINT 'Closing and Deallocating cursor: objectionCursor';
		CLOSE objectionCursor;
		DEALLOCATE objectionCursor;

		---------------------------------------------------------------------------
		-- WITHDRAWAL
		---------------------------------------------------------------------------
		DECLARE	withdrawalCursor CURSOR LOCAL FAST_FORWARD FOR
		SELECT	NotificationId, [Date], Reasons
		FROM	[ImportNotification].[Withdrawn];

		OPEN	withdrawalCursor;

		FETCH NEXT FROM withdrawalCursor INTO @NotificationId, @Date, @Reasons;

		SET	@CursorCount = 0;
		WHILE @@FETCH_STATUS = 0
		BEGIN
			SET @CursorCount = @CursorCount + 1;

			UPDATE	nd
			SET		nd.WithdrawnDate = @Date,
					nd.WithdrawnReason = @Reasons
			FROM	[ImportNotification].[NotificationDates] nd
			INNER JOIN
					[ImportNotification].[NotificationAssessment] na
				ON	na.Id = nd.NotificationAssessmentId
			WHERE	na.NotificationApplicationId = @NotificationId;

			FETCH NEXT FROM withdrawalCursor INTO @NotificationId, @Date, @Reasons;
		END
		PRINT CONCAT('withdrawalCursor updated ', @CursorCount, ' rows');

		PRINT 'Closing and Deallocating cursor: withdrawalCursor';
		CLOSE withdrawalCursor;
		DEALLOCATE withdrawalCursor;

	--ROLLBACK
	COMMIT
END TRY
BEGIN CATCH
    DECLARE @ErrorLine INT
    DECLARE @ErrorMessage NVARCHAR(4000);
    DECLARE @ErrorSeverity INT;
    DECLARE @ErrorState INT;

	IF CURSOR_STATUS('local', 'objectionCursor') >= 0
	BEGIN
		PRINT 'Closing and Deallocating cursor: objectionCursor';
		CLOSE objectionCursor;
		DEALLOCATE objectionCursor;
	END;

	IF CURSOR_STATUS('local', 'withdrawalCursor') >= 0
	BEGIN
		PRINT 'Closing and Deallocating cursor: withdrawalCursor';
		CLOSE withdrawalCursor;
		DEALLOCATE withdrawalCursor;
	END;

    SELECT
        @ErrorLine = ERROR_LINE(),
        @ErrorMessage = ERROR_MESSAGE(),
        @ErrorSeverity = ERROR_SEVERITY(),
        @ErrorState = ERROR_STATE();

    -- Use RAISERROR inside the CATCH block to return error
    -- information about the original error that caused
    -- execution to jump to the CATCH block.
    RAISERROR ('Error: %s on line %d',
                @ErrorSeverity, -- Severity.
                @ErrorState, -- State.
                @ErrorMessage, -- Message text.
                @ErrorLine);

    IF @@TRANCOUNT > 0
    BEGIN
        PRINT 'Error found...'
        ROLLBACK
        PRINT '...Rolled back'
    END
END CATCH