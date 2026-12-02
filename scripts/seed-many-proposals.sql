-- 250 propostas de carga (sufixo "-carga") sobre o catálogo existente. Rode depois do seed-demo-data.sql.

SET NAMES utf8mb4;

DROP PROCEDURE IF EXISTS SeedManyProposals;

DELIMITER //

CREATE PROCEDURE SeedManyProposals(IN proposal_count INT)
BEGIN
  DECLARE owner_id CHAR(36);
  DECLARE now_utc DATETIME(6) DEFAULT UTC_TIMESTAMP(6);
  DECLARE client_count INT DEFAULT 0;
  DECLARE equipment_count INT DEFAULT 0;

  SELECT Id INTO owner_id FROM Users WHERE Role IN ('Comercial', 'Admin') ORDER BY Role = 'Admin', CreatedAt LIMIT 1;
  IF owner_id IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Cadastre um usuario Admin ou Comercial antes de rodar o seed.';
  END IF;

  DROP TEMPORARY TABLE IF EXISTS SeedNumbers;
  DROP TEMPORARY TABLE IF EXISTS SeedClients;
  DROP TEMPORARY TABLE IF EXISTS SeedEquipments;
  DROP TEMPORARY TABLE IF EXISTS SeedProposal;
  DROP TEMPORARY TABLE IF EXISTS SeedItem;

  CREATE TEMPORARY TABLE SeedNumbers (N INT PRIMARY KEY);
  INSERT INTO SeedNumbers (N)
  WITH RECURSIVE seq (n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < proposal_count)
  SELECT n FROM seq;

  CREATE TEMPORARY TABLE SeedClients (Rn INT AUTO_INCREMENT PRIMARY KEY, Id CHAR(36));
  INSERT INTO SeedClients (Id) SELECT Id FROM Companies ORDER BY CreatedAt, Id;

  CREATE TEMPORARY TABLE SeedEquipments (Rn INT AUTO_INCREMENT PRIMARY KEY, Id CHAR(36), TechnologyId CHAR(36));
  INSERT INTO SeedEquipments (Id, TechnologyId)
  SELECT e.Id,
         (SELECT t.Id FROM EquipmentTechnologies t
          WHERE t.EquipmentId = e.Id
            AND EXISTS (SELECT 1 FROM Services s WHERE s.EquipmentId = e.Id AND s.TechnologyId = t.TechnologyId)
          ORDER BY t.CreatedAt, t.Name LIMIT 1)
  FROM Equipments e
  WHERE e.IsActive = 1
    AND EXISTS (SELECT 1 FROM EquipmentTechnologies t JOIN Services s ON s.EquipmentId = t.EquipmentId AND s.TechnologyId = t.TechnologyId
                WHERE t.EquipmentId = e.Id)
  ORDER BY e.CreatedAt, e.Id;

  SELECT COUNT(*) INTO client_count FROM SeedClients;
  SELECT COUNT(*) INTO equipment_count FROM SeedEquipments;
  IF client_count = 0 OR equipment_count = 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'O seed precisa de clientes e de equipamentos ativos com tecnologia e servico.';
  END IF;

  START TRANSACTION;

  DELETE FROM Proposals WHERE Id LIKE '61000000-%';

  CREATE TEMPORARY TABLE SeedProposal (
    Id CHAR(36) PRIMARY KEY, N INT, CompanyId CHAR(36), Status VARCHAR(20), Stage VARCHAR(30),
    CreatedAt DATETIME(6), DecisionAfterDays INT NULL
  );
  INSERT INTO SeedProposal
  SELECT CONCAT('61000000-0000-0000-0000-', LPAD(n.N, 12, '0')),
         n.N,
         c.Id,
         CASE WHEN n.N MOD 10 IN (1, 2, 3, 4) THEN 'Aprovada' WHEN n.N MOD 10 IN (5, 6) THEN 'Reprovada' ELSE 'Emitida' END,
         CASE
           WHEN n.N MOD 10 IN (1, 2) THEN 'Concluida'
           WHEN n.N MOD 10 = 3 THEN 'EmExecucao'
           WHEN n.N MOD 10 IN (7, 8) THEN 'AguardandoCliente'
           ELSE 'EmAnalise'
         END,
         DATE_SUB(now_utc, INTERVAL (n.N MOD 180) DAY),
         CASE WHEN n.N MOD 10 IN (1, 2, 3, 4, 5, 6) THEN 1 + (n.N MOD 9) ELSE NULL END
  FROM SeedNumbers n
  JOIN SeedClients c ON c.Rn = ((n.N - 1) MOD client_count) + 1;

  CREATE TEMPORARY TABLE SeedItem (Id CHAR(36) PRIMARY KEY, ProposalId CHAR(36), N INT, Ord INT, EquipmentId CHAR(36), TechnologyId CHAR(36));
  INSERT INTO SeedItem
  SELECT CONCAT('c1000000-0000-0000-0000-', LPAD(sp.N * 10 + k.Ord, 12, '0')), sp.Id, sp.N, k.Ord, e.Id, e.TechnologyId
  FROM SeedProposal sp
  JOIN (SELECT 0 AS Ord UNION ALL SELECT 1) k ON k.Ord = 0 OR (sp.N MOD 3 = 0 AND equipment_count > 1)
  JOIN SeedEquipments e ON e.Rn = ((sp.N * 3 + k.Ord) MOD equipment_count) + 1;

  INSERT INTO Proposals (
    Id, CompanyId, UserId, Code, Revision, Status, Stage, TotalPrice, Notes, RevisionReason,
    ClientName, ClientTradeName, ClientCnpj, ClientStateRegistration, ClientMunicipalRegistration,
    ClientEmail, ClientPhone, ClientFullAddress, ClientCity, ClientState, ClientVersion,
    ContactId, ContactName, ContactEmail, ContactPhone, ContactRole,
    TotalEquipmentQuantity, TotalSampleQuantity, MaxDeadlineDays, CreatedAt, UpdatedAt,
    OriginalIssuedAt, Language, ResultLanguage, RequestedAt, DeliverableCodes,
    DiscountType, DiscountValue, PaymentMethod, Installments, PaymentTermsText, LaboratoryId, LaboratoryName)
  SELECT
    sp.Id, c.Id, owner_id,
    CONCAT('v', YEAR(sp.CreatedAt), '-', LPAD(sp.N, 4, '0'), '-carga'), 0, sp.Status, sp.Stage, 0, '', '',
    c.Name, c.TradeName, c.Cnpj, c.StateRegistration, c.MunicipalRegistration,
    COALESCE(NULLIF(c.Email, ''), ct.Email, ''), COALESCE(NULLIF(c.Phone, ''), ct.Phone, ''),
    IF(c.Street = '' AND c.City = '', c.Address,
       CONCAT_WS(' - ', CONCAT_WS(', ', NULLIF(c.Street, ''), NULLIF(c.Number, ''), NULLIF(c.Complement, '')),
                 NULLIF(c.District, ''), NULLIF(CONCAT_WS('/', NULLIF(c.City, ''), NULLIF(c.State, '')), ''),
                 IF(c.ZipCode = '', NULL, CONCAT('CEP ', c.ZipCode)))),
    c.City, c.State, c.Version,
    ct.Id, COALESCE(ct.Name, ''), COALESCE(ct.Email, ''), COALESCE(ct.Phone, ''), COALESCE(ct.Role, ''),
    0, 0, 0, sp.CreatedAt, NULL,
    sp.CreatedAt, 'Portugues', 'Portugues', DATE(DATE_SUB(sp.CreatedAt, INTERVAL 1 + (sp.N MOD 5) DAY)),
    CASE sp.N MOD 4 WHEN 0 THEN '' WHEN 1 THEN ',1,' WHEN 2 THEN ',2,' ELSE ',1,4,' END,
    'Percentual', (sp.N MOD 4) * 2.5,
    CASE sp.N MOD 3 WHEN 0 THEN 'AVista' WHEN 1 THEN 'Parcelado' ELSE 'ConformeCadastro' END,
    IF(sp.N MOD 3 = 1, 2 + (sp.N MOD 5), NULL),
    CASE sp.N MOD 3 WHEN 0 THEN 'À vista'
                    WHEN 1 THEN CONCAT('Parcelado em ', 2 + (sp.N MOD 5), ' vezes')
                    ELSE COALESCE(NULLIF(c.DefaultPaymentTerms, ''), 'À vista') END,
    (SELECT l.Id FROM Laboratories l WHERE l.IsActive = 1 ORDER BY l.CreatedAt LIMIT 1),
    COALESCE((SELECT l.Name FROM Laboratories l WHERE l.IsActive = 1 ORDER BY l.CreatedAt LIMIT 1), '')
  FROM SeedProposal sp
  JOIN Companies c ON c.Id = sp.CompanyId
  LEFT JOIN (
    SELECT x.*, ROW_NUMBER() OVER (PARTITION BY x.CompanyId ORDER BY x.CreatedAt) AS rn FROM Contacts x
  ) ct ON ct.CompanyId = c.Id AND ct.rn = 1;

  INSERT INTO ProposalItems (
    Id, ProposalId, `Order`, EquipmentId, EquipmentVersion, EquipmentName, EquipmentModelName,
    ManufacturerId, ManufacturerName, Requirement, Scope, TechnologyId, TechnologyName, TechnologyDescription,
    CriticalAnalysisId, CriticalAnalysisVersion, CriticalAnalysisTitle, CriticalAnalysisContent,
    EngineerHours, TechnicianHours, EquipmentQuantity, SampleQuantity, Subtotal, CreatedAt, UpdatedAt)
  SELECT
    si.Id, si.ProposalId, si.Ord, e.Id, e.Version, e.Name, e.Model,
    m.Id, m.Name, '', '', t.Id, t.Name, t.Description,
    '00000000-0000-0000-0000-000000000000', 0, '', '', 0, 0,
    1 + (si.N MOD 12), si.N MOD 3, 0, p.CreatedAt, NULL
  FROM SeedItem si
  JOIN Proposals p ON p.Id = si.ProposalId
  JOIN Equipments e ON e.Id = si.EquipmentId
  JOIN Manufacturers m ON m.Id = e.ManufacturerId
  JOIN EquipmentTechnologies t ON t.Id = si.TechnologyId;

  INSERT INTO ProposalServices (
    Id, ProposalId, ProposalItemId, ServiceId, ServiceVersion, Description, Type, Classification, DeadlineDays,
    PriceAtTime, BasePriceAtTime, FinancialPriceAtTime, CommercialPriceAtTime, CommercialWeightAtTime,
    Quantity, LineTotal, RoleHoursJson, CreatedAt, UpdatedAt)
  SELECT
    UUID(), i.ProposalId, i.Id, s.Id, s.Version,
    CONCAT(IF(e.Type = 'Calibracao', 'Calibração', 'Ensaio'), ' de ', i.TechnologyName, ' — ', e.Name), s.Type,
    IF(e.IsAccredited = 1, 'Acreditado', NULL), s.DeadlineDays,
    s.Price, s.BasePrice, s.FinancialPrice, s.CommercialPrice, s.CommercialWeight,
    i.EquipmentQuantity, ROUND(s.Price * i.EquipmentQuantity, 2),
    COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('Role', r.Role, 'Hours', r.Hours, 'HourlyRate', r.HourlyRate,
                                               'BasePrice', ROUND(r.Hours * r.HourlyRate, 2)))
              FROM ServiceRoleHours r WHERE r.ServiceId = s.Id), JSON_ARRAY()),
    i.CreatedAt, NULL
  FROM ProposalItems i
  JOIN SeedItem si ON si.Id = i.Id
  JOIN Equipments e ON e.Id = i.EquipmentId
  JOIN EquipmentTechnologies et ON et.Id = i.TechnologyId
  JOIN (
    SELECT x.*, ROW_NUMBER() OVER (PARTITION BY x.EquipmentId, x.TechnologyId ORDER BY x.CreatedAt, x.Id) AS rn FROM Services x
  ) s ON s.EquipmentId = i.EquipmentId AND s.TechnologyId = et.TechnologyId AND s.rn <= 1 + (si.N MOD 2);

  UPDATE ProposalItems i
  SET i.Subtotal = (SELECT COALESCE(SUM(ps.LineTotal), 0) FROM ProposalServices ps WHERE ps.ProposalItemId = i.Id),
      i.EngineerHours = (SELECT COALESCE(SUM(s.EngineerHours), 0) FROM ProposalServices ps JOIN Services s ON s.Id = ps.ServiceId WHERE ps.ProposalItemId = i.Id),
      i.TechnicianHours = (SELECT COALESCE(SUM(s.TechnicianHours), 0) FROM ProposalServices ps JOIN Services s ON s.Id = ps.ServiceId WHERE ps.ProposalItemId = i.Id)
  WHERE i.ProposalId LIKE '61000000-%';

  -- Selo Anatel automático para propostas com equipamento acreditado: o entregável 3 entra sem tirar os demais.
  UPDATE Proposals p
  SET p.NatelClassification = 'Acreditado',
      p.DeliverableCodes = CONCAT(',', CONCAT_WS(',', IF(p.DeliverableCodes LIKE '%,1,%', '1', NULL), IF(p.DeliverableCodes LIKE '%,2,%', '2', NULL),
                                                 '3', IF(p.DeliverableCodes LIKE '%,4,%', '4', NULL)), ',')
  WHERE p.Id LIKE '61000000-%'
    AND EXISTS (SELECT 1 FROM ProposalServices ps WHERE ps.ProposalId = p.Id AND ps.Classification = 'Acreditado');

  UPDATE Proposals p
  JOIN SeedProposal sp ON sp.Id = p.Id
  SET p.TotalPrice = (SELECT COALESCE(SUM(i.Subtotal), 0) FROM ProposalItems i WHERE i.ProposalId = p.Id),
      p.TotalEquipmentQuantity = (SELECT COALESCE(SUM(i.EquipmentQuantity), 0) FROM ProposalItems i WHERE i.ProposalId = p.Id),
      p.TotalSampleQuantity = (SELECT COALESCE(SUM(i.SampleQuantity), 0) FROM ProposalItems i WHERE i.ProposalId = p.Id),
      p.MaxDeadlineDays = (SELECT COALESCE(MAX(ps.DeadlineDays), 0) FROM ProposalServices ps WHERE ps.ProposalId = p.Id),
      p.DecidedAt = IF(sp.DecisionAfterDays IS NULL, NULL, DATE_ADD(p.CreatedAt, INTERVAL sp.DecisionAfterDays DAY)),
      p.ApprovedAt = IF(sp.Status = 'Aprovada', DATE_ADD(p.CreatedAt, INTERVAL sp.DecisionAfterDays DAY), NULL),
      p.UpdatedAt = IF(sp.DecisionAfterDays IS NULL, NULL, DATE_ADD(p.CreatedAt, INTERVAL sp.DecisionAfterDays DAY));

  -- Valor interno/subcontratado, desconto e valor final (mesmas contas do sistema).
  UPDATE Proposals p
  SET p.InternalValue = COALESCE((SELECT SUM(ps.LineTotal) FROM ProposalServices ps WHERE ps.ProposalId = p.Id AND ps.Type = 'Interno'), 0),
      p.SubcontractedValue = COALESCE((SELECT SUM(ps.LineTotal) FROM ProposalServices ps WHERE ps.ProposalId = p.Id AND ps.Type = 'Externo'), 0),
      p.DiscountAmount = IF(p.DiscountType = 'Percentual', ROUND(p.TotalPrice * p.DiscountValue / 100, 2), LEAST(p.DiscountValue, p.TotalPrice)),
      p.FinalPrice = p.TotalPrice - p.DiscountAmount
  WHERE p.Id LIKE '61000000-%';

  UPDATE Proposals p
  SET p.ExpectedDeliveryAt = DATE_ADD(p.ApprovedAt, INTERVAL p.MaxDeadlineDays DAY)
  WHERE p.Id LIKE '61000000-%' AND p.ApprovedAt IS NOT NULL;

  INSERT INTO ProposalEvents (Id, ProposalId, Type, FromValue, ToValue, UserId, UserName, CreatedAt, UpdatedAt)
  SELECT UUID(), p.Id, 'Created', NULL, CONCAT(p.Code, ' Rev.00'), owner_id, u.Name, p.CreatedAt, NULL
  FROM Proposals p JOIN Users u ON u.Id = owner_id
  WHERE p.Id LIKE '61000000-%';

  INSERT INTO ProposalEvents (Id, ProposalId, Type, FromValue, ToValue, UserId, UserName, CreatedAt, UpdatedAt)
  SELECT UUID(), p.Id, 'StatusChanged', '1', IF(p.Status = 'Aprovada', '2', '3'), NULL,
         CONCAT('Cliente (', IF(p.ContactName = '', p.ClientName, p.ContactName), ')'), p.DecidedAt, NULL
  FROM Proposals p
  WHERE p.Id LIKE '61000000-%' AND p.DecidedAt IS NOT NULL;

  COMMIT;

  DROP TEMPORARY TABLE IF EXISTS SeedNumbers;
  DROP TEMPORARY TABLE IF EXISTS SeedClients;
  DROP TEMPORARY TABLE IF EXISTS SeedEquipments;
  DROP TEMPORARY TABLE IF EXISTS SeedProposal;
  DROP TEMPORARY TABLE IF EXISTS SeedItem;
END //

DELIMITER ;

CALL SeedManyProposals(250);
DROP PROCEDURE IF EXISTS SeedManyProposals;
