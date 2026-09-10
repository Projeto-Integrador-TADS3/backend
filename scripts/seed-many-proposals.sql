SET NAMES utf8mb4;

DROP PROCEDURE IF EXISTS SeedManyProposals;

DELIMITER //

CREATE PROCEDURE SeedManyProposals(IN proposal_count INT)
BEGIN
  DECLARE proposal_index INT DEFAULT 1;
  DECLARE service_index INT DEFAULT 1;
  DECLARE service_count INT DEFAULT 0;
  DECLARE client_count INT DEFAULT 0;
  DECLARE services_count INT DEFAULT 0;
  DECLARE proposal_id CHAR(36);
  DECLARE selected_client_id CHAR(36);
  DECLARE selected_service_id CHAR(36);
  DECLARE selected_status VARCHAR(20);
  DECLARE selected_created_at DATETIME(6);

  DROP TEMPORARY TABLE IF EXISTS SeedClients;
  DROP TEMPORARY TABLE IF EXISTS SeedServices;

  CREATE TEMPORARY TABLE SeedClients (
    RowNumber INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Id CHAR(36) NOT NULL
  );

  CREATE TEMPORARY TABLE SeedServices (
    RowNumber INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Id CHAR(36) NOT NULL,
    Price DECIMAL(18, 2) NOT NULL,
    BasePrice DECIMAL(18, 2) NOT NULL,
    FinancialPrice DECIMAL(18, 2) NOT NULL,
    CommercialPrice DECIMAL(18, 2) NOT NULL,
    CommercialWeight DECIMAL(5, 2) NOT NULL
  );

  INSERT INTO SeedClients (Id)
  SELECT Id
  FROM Companies
  ORDER BY CreatedAt, Id;

  INSERT INTO SeedServices (Id, Price, BasePrice, FinancialPrice, CommercialPrice, CommercialWeight)
  SELECT Id, Price, BasePrice, FinancialPrice, CommercialPrice, CommercialWeight
  FROM Services
  ORDER BY CreatedAt, Id;

  SELECT COUNT(*) INTO client_count FROM SeedClients;
  SELECT COUNT(*) INTO services_count FROM SeedServices;

  IF client_count = 0 OR services_count = 0 THEN
    SIGNAL SQLSTATE '45000'
      SET MESSAGE_TEXT = 'Seed requires clients and services before generating proposals.';
  END IF;

  START TRANSACTION;

  WHILE proposal_index <= proposal_count DO
    SET proposal_id = UUID();

    SELECT Id INTO selected_client_id
    FROM SeedClients
    WHERE RowNumber = ((proposal_index - 1) MOD client_count) + 1;

    SET selected_status = CASE
      WHEN proposal_index MOD 10 IN (1, 2, 3, 4) THEN 'Aprovada'
      WHEN proposal_index MOD 10 IN (5, 6) THEN 'Reprovada'
      ELSE 'Emitida'
    END;

    SET selected_created_at = DATE_SUB(
      NOW(6),
      INTERVAL (proposal_index MOD 180) DAY
    );

    INSERT INTO Proposals (
      Id,
      CompanyId,
      Code,
      UserId,
      Status,
      TotalPrice,
      CreatedAt,
      UpdatedAt,
      ApprovedAt
    ) VALUES (
      proposal_id,
      selected_client_id,
      CONCAT('v', YEAR(selected_created_at), '-', LPAD(9000 + proposal_index, 4, '0'), '-serv-crv'),
      '20000000-0000-0000-0000-000000000001',
      selected_status,
      0,
      selected_created_at,
      IF(selected_status = 'Emitida', NULL, DATE_ADD(selected_created_at, INTERVAL 2 DAY)),
      IF(selected_status = 'Aprovada', DATE_ADD(selected_created_at, INTERVAL 2 DAY), NULL)
    );

    INSERT INTO ProposalSequences (Year, LastSequence, Version)
    VALUES (YEAR(selected_created_at), 9000 + proposal_index, 0)
    ON DUPLICATE KEY UPDATE LastSequence = GREATEST(LastSequence, VALUES(LastSequence));

    SET service_count = 2 + (proposal_index MOD 4);
    SET service_index = 1;

    WHILE service_index <= service_count DO
      SELECT Id INTO selected_service_id
      FROM SeedServices
      WHERE RowNumber = (((proposal_index * 7) + service_index - 1) MOD services_count) + 1;

      INSERT INTO ProposalServices (
        Id,
        ProposalId,
        ServiceId,
        PriceAtTime,
        BasePriceAtTime,
        FinancialPriceAtTime,
        CommercialPriceAtTime,
        CommercialWeightAtTime,
        CreatedAt,
        UpdatedAt
      )
      SELECT
        UUID(),
        proposal_id,
        Id,
        Price,
        BasePrice,
        FinancialPrice,
        CommercialPrice,
        CommercialWeight,
        selected_created_at,
        NULL
      FROM SeedServices
      WHERE Id = selected_service_id;

      SET service_index = service_index + 1;
    END WHILE;

    UPDATE Proposals
    SET TotalPrice = (
      SELECT COALESCE(SUM(PriceAtTime), 0)
      FROM ProposalServices
      WHERE ProposalId = proposal_id
    )
    WHERE Id = proposal_id;

    SET proposal_index = proposal_index + 1;
  END WHILE;

  COMMIT;

  DROP TEMPORARY TABLE IF EXISTS SeedClients;
  DROP TEMPORARY TABLE IF EXISTS SeedServices;
END //

DELIMITER ;

CALL SeedManyProposals(250);

DROP PROCEDURE IF EXISTS SeedManyProposals;
