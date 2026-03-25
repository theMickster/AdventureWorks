-- Sales order lines need an offer that is valid today. "No Discount" (offer 1) ended on 2014-11-30.
UPDATE [Sales].[SpecialOffer]
SET    [EndDate] = '99991231',
       [ModifiedDate] = GETDATE()
WHERE  [SpecialOfferID] = 1
       AND [EndDate] < '99991231';
GO
