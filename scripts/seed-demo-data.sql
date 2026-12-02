-- Dados de demonstração do EASY. Requer as migrations aplicadas e um usuário Admin.
-- Pode ser repetido: recria apenas os próprios registros.

SET NAMES utf8mb4;

DROP PROCEDURE IF EXISTS SeedDemoData;

DELIMITER //

CREATE PROCEDURE SeedDemoData()
BEGIN
  DECLARE owner_id CHAR(36);
  DECLARE now_utc DATETIME(6) DEFAULT UTC_TIMESTAMP(6);

  SELECT Id INTO owner_id FROM Users WHERE Role = 'Admin' ORDER BY CreatedAt LIMIT 1;
  IF owner_id IS NULL THEN
    SIGNAL SQLSTATE '45000'
      SET MESSAGE_TEXT = 'Crie o usuario Admin inicial antes de rodar o seed (veja o README).';
  END IF;

  -- As propostas de exemplo usam os códigos v<ano>-0001 a -0014. Em um banco que já tem propostas reais com esses
  -- códigos o carregamento colidiria no meio; melhor recusar antes, com a explicação.
  IF EXISTS (SELECT 1 FROM Proposals
             WHERE Id NOT LIKE '60000000-%'
               AND Code REGEXP CONCAT('^v', YEAR(now_utc), '-00(0[1-9]|1[0-4])-serv-crv$')) THEN
    SIGNAL SQLSTATE '45000'
      SET MESSAGE_TEXT = 'O banco ja tem propostas com os codigos 0001 a 0014. Use um banco vazio ou so o seed de volume (--volume).';
  END IF;

  START TRANSACTION;

  UPDATE Proposals SET PreviousRevisionId = NULL, SupersededByProposalId = NULL WHERE Id LIKE '60000000-%';
  DELETE FROM Proposals WHERE Id LIKE '60000000-%';

  INSERT INTO Manufacturers (Id, Name, Version, CreatedAt, UpdatedAt) VALUES
  ('10000000-0000-0000-0000-000000000001', 'Dell Technologies', 1, now_utc, NULL),
  ('10000000-0000-0000-0000-000000000002', 'HP Enterprise', 1, now_utc, NULL),
  ('10000000-0000-0000-0000-000000000003', 'Lenovo', 1, now_utc, NULL),
  ('10000000-0000-0000-0000-000000000004', 'Cisco', 1, now_utc, NULL),
  ('10000000-0000-0000-0000-000000000005', 'APC Schneider', 1, now_utc, NULL)
  ON DUPLICATE KEY UPDATE Name = VALUES(Name);

  -- Modelos pertencem ao fabricante (sem tela própria; criados ao salvar o equipamento).
  INSERT INTO ManufacturerModels (Id, ManufacturerId, Name, CreatedAt, UpdatedAt) VALUES
  ('e0000000-0000-0000-0000-000000000001', '10000000-0000-0000-0000-000000000001', 'R750xs', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000002', '10000000-0000-0000-0000-000000000001', 'PowerVault ME5024', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000003', '10000000-0000-0000-0000-000000000002', 'DL380 Gen11', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000004', '10000000-0000-0000-0000-000000000002', 'EliteBook 840 G10', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000005', '10000000-0000-0000-0000-000000000003', 'ThinkStation P3', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000006', '10000000-0000-0000-0000-000000000003', 'ThinkCentre M90q', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000007', '10000000-0000-0000-0000-000000000004', 'Catalyst 9500', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000008', '10000000-0000-0000-0000-000000000004', 'Firepower 1120', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000009', '10000000-0000-0000-0000-000000000004', 'Catalyst 9162I', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000010', '10000000-0000-0000-0000-000000000005', 'Smart-UPS SRT 3000', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000011', '10000000-0000-0000-0000-000000000005', 'AP8941', now_utc, NULL),
  ('e0000000-0000-0000-0000-000000000012', '10000000-0000-0000-0000-000000000001', 'R640', now_utc, NULL)
  ON DUPLICATE KEY UPDATE UpdatedAt = UpdatedAt;

  -- Tipo (Ensaio/Calibração) e acreditação: equipamento acreditado gera o selo Anatel na proposta.
  INSERT INTO Equipments (Id, Name, ManufacturerId, Model, ManufacturerModelId, Type, IsAccredited, IsActive, Version, CreatedAt, UpdatedAt) VALUES
  ('40000000-0000-0000-0000-000000000001', 'Servidor Rack PowerEdge', '10000000-0000-0000-0000-000000000001', 'R750xs', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000001' AND Name = 'R750xs'), 'Ensaio', 0, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000002', 'Storage Corporativo', '10000000-0000-0000-0000-000000000001', 'PowerVault ME5024', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000001' AND Name = 'PowerVault ME5024'), 'Ensaio', 0, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000003', 'Servidor HPE ProLiant', '10000000-0000-0000-0000-000000000002', 'DL380 Gen11', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000002' AND Name = 'DL380 Gen11'), 'Ensaio', 0, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000004', 'Notebook Corporativo', '10000000-0000-0000-0000-000000000002', 'EliteBook 840 G10', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000002' AND Name = 'EliteBook 840 G10'), 'Ensaio', 1, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000005', 'Workstation CAD', '10000000-0000-0000-0000-000000000003', 'ThinkStation P3', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000003' AND Name = 'ThinkStation P3'), 'Ensaio', 0, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000006', 'Desktop Operacional', '10000000-0000-0000-0000-000000000003', 'ThinkCentre M90q', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000003' AND Name = 'ThinkCentre M90q'), 'Ensaio', 0, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000007', 'Switch Core', '10000000-0000-0000-0000-000000000004', 'Catalyst 9500', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000004' AND Name = 'Catalyst 9500'), 'Ensaio', 1, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000008', 'Firewall de Borda', '10000000-0000-0000-0000-000000000004', 'Firepower 1120', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000004' AND Name = 'Firepower 1120'), 'Ensaio', 0, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000009', 'Access Point Wi-Fi 6', '10000000-0000-0000-0000-000000000004', 'Catalyst 9162I', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000004' AND Name = 'Catalyst 9162I'), 'Ensaio', 1, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000010', 'Nobreak Rack', '10000000-0000-0000-0000-000000000005', 'Smart-UPS SRT 3000', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000005' AND Name = 'Smart-UPS SRT 3000'), 'Calibracao', 0, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000011', 'PDU Gerenciável', '10000000-0000-0000-0000-000000000005', 'AP8941', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000005' AND Name = 'AP8941'), 'Calibracao', 0, 1, 1, now_utc, NULL),
  ('40000000-0000-0000-0000-000000000012', 'Servidor Legado', '10000000-0000-0000-0000-000000000001', 'R640', (SELECT Id FROM ManufacturerModels WHERE ManufacturerId = '10000000-0000-0000-0000-000000000001' AND Name = 'R640'), 'Ensaio', 0, 0, 1, now_utc, NULL)
  ON DUPLICATE KEY UPDATE Name = VALUES(Name), ManufacturerId = VALUES(ManufacturerId), Model = VALUES(Model),
    ManufacturerModelId = VALUES(ManufacturerModelId), Type = VALUES(Type), IsAccredited = VALUES(IsAccredited),
    IsActive = VALUES(IsActive);

  -- Catálogo de tecnologias (dropdown de seleção).
  INSERT INTO Technologies (Id, Name, CreatedAt, UpdatedAt) VALUES
  ('d0000000-0000-0000-0000-000000000001', 'Rede 10GbE', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000002', 'Rede 25GbE', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000003', 'iSCSI', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000004', 'Fibre Channel', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000006', 'Wi-Fi 6E', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000007', 'LTE', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000008', 'GPU NVIDIA RTX', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000009', 'Ethernet 1GbE', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000010', 'Ethernet 40GbE', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000011', 'PoE+', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000012', 'VPN IPsec', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000013', 'Wi-Fi 6', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000014', 'Bluetooth LE', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000015', 'Online dupla conversão', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000016', 'Monitoramento SNMP', now_utc, NULL),
  ('d0000000-0000-0000-0000-000000000017', 'Rede 1GbE', now_utc, NULL)
  ON DUPLICATE KEY UPDATE UpdatedAt = UpdatedAt;

  -- Tecnologias de cada equipamento, com o escopo por tecnologia.
  DELETE FROM EquipmentTechnologies WHERE Id LIKE 'a0000000-%';
  INSERT INTO EquipmentTechnologies (Id, EquipmentId, TechnologyId, Name, Description, CreatedAt, UpdatedAt) VALUES
  ('a0000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001', (SELECT Id FROM Technologies WHERE Name = 'Rede 10GbE'), 'Rede 10GbE', '<p>Interfaces SFP+ 10 Gb.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000001', (SELECT Id FROM Technologies WHERE Name = 'Rede 25GbE'), 'Rede 25GbE', '<p>Interfaces SFP28 25 Gb.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000002', (SELECT Id FROM Technologies WHERE Name = 'iSCSI'), 'iSCSI', '<p>Acesso em bloco via iSCSI.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000004', '40000000-0000-0000-0000-000000000002', (SELECT Id FROM Technologies WHERE Name = 'Fibre Channel'), 'Fibre Channel', '<p>Acesso em bloco via FC 32 Gb.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000005', '40000000-0000-0000-0000-000000000003', (SELECT Id FROM Technologies WHERE Name = 'Rede 10GbE'), 'Rede 10GbE', '<p>Interfaces SFP+ 10 Gb.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000006', '40000000-0000-0000-0000-000000000004', (SELECT Id FROM Technologies WHERE Name = 'Wi-Fi 6E'), 'Wi-Fi 6E', '<p>Rede sem fio 6 GHz.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000007', '40000000-0000-0000-0000-000000000004', (SELECT Id FROM Technologies WHERE Name = 'LTE'), 'LTE', '<p>Modem 4G integrado.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000008', '40000000-0000-0000-0000-000000000005', (SELECT Id FROM Technologies WHERE Name = 'GPU NVIDIA RTX'), 'GPU NVIDIA RTX', '<p>Placa de vídeo profissional.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000009', '40000000-0000-0000-0000-000000000006', (SELECT Id FROM Technologies WHERE Name = 'Ethernet 1GbE'), 'Ethernet 1GbE', '<p>Rede cabeada padrão.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000010', '40000000-0000-0000-0000-000000000007', (SELECT Id FROM Technologies WHERE Name = 'Ethernet 40GbE'), 'Ethernet 40GbE', '<p>Uplinks QSFP+.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000011', '40000000-0000-0000-0000-000000000007', (SELECT Id FROM Technologies WHERE Name = 'PoE+'), 'PoE+', '<p>Alimentação de dispositivos pela rede.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000012', '40000000-0000-0000-0000-000000000008', (SELECT Id FROM Technologies WHERE Name = 'VPN IPsec'), 'VPN IPsec', '<p>Túneis site-to-site.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000013', '40000000-0000-0000-0000-000000000009', (SELECT Id FROM Technologies WHERE Name = 'Wi-Fi 6'), 'Wi-Fi 6', '<p>802.11ax 2,4 e 5 GHz.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000014', '40000000-0000-0000-0000-000000000009', (SELECT Id FROM Technologies WHERE Name = 'Bluetooth LE'), 'Bluetooth LE', '<p>Rádio BLE para localização.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000015', '40000000-0000-0000-0000-000000000010', (SELECT Id FROM Technologies WHERE Name = 'Online dupla conversão'), 'Online dupla conversão', '<p>Topologia online.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000016', '40000000-0000-0000-0000-000000000011', (SELECT Id FROM Technologies WHERE Name = 'Monitoramento SNMP'), 'Monitoramento SNMP', '<p>Gerência via SNMP v3.</p>', now_utc, NULL),
  ('a0000000-0000-0000-0000-000000000017', '40000000-0000-0000-0000-000000000012', (SELECT Id FROM Technologies WHERE Name = 'Rede 1GbE'), 'Rede 1GbE', '<p>Interfaces legadas.</p>', now_utc, NULL);

  -- Serviço = equipamento + tecnologia + tipo (sem descrição). Horas operacionais definidas pelo Engenheiro.
  INSERT INTO Services (Id, EquipmentId, TechnologyId, Price, BasePrice, FinancialPrice, CommercialPrice, CommercialWeight, DeadlineDays, Type, EngineerHours, TechnicianHours, Version, CreatedAt, UpdatedAt) VALUES
  ('50000000-0000-0000-0000-000000000001', '40000000-0000-0000-0000-000000000001', (SELECT Id FROM Technologies WHERE Name = 'Rede 10GbE'), 1850, 1850, 1850, 1850, 100, 3, 'Externo', 8, 12, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000002', '40000000-0000-0000-0000-000000000001', (SELECT Id FROM Technologies WHERE Name = 'Rede 10GbE'), 2200, 2200, 2200, 2200, 100, 4, 'Interno', 8, 12, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000003', '40000000-0000-0000-0000-000000000002', (SELECT Id FROM Technologies WHERE Name = 'Fibre Channel'), 3200, 3200, 3200, 3200, 100, 5, 'Interno', 8, 12, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000004', '40000000-0000-0000-0000-000000000002', (SELECT Id FROM Technologies WHERE Name = 'Fibre Channel'), 2800, 2800, 2800, 2800, 100, 4, 'Externo', 8, 12, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000005', '40000000-0000-0000-0000-000000000003', (SELECT Id FROM Technologies WHERE Name = 'Rede 10GbE'), 2600, 2600, 2600, 2600, 100, 4, 'Interno', 8, 12, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000006', '40000000-0000-0000-0000-000000000003', (SELECT Id FROM Technologies WHERE Name = 'Rede 10GbE'), 1950, 1950, 1950, 1950, 100, 3, 'Externo', 8, 12, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000007', '40000000-0000-0000-0000-000000000004', (SELECT Id FROM Technologies WHERE Name = 'Wi-Fi 6E'), 480, 480, 480, 480, 100, 2, 'Interno', 2, 3, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000008', '40000000-0000-0000-0000-000000000004', (SELECT Id FROM Technologies WHERE Name = 'Wi-Fi 6E'), 650, 650, 650, 650, 100, 2, 'Externo', 2, 3, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000009', '40000000-0000-0000-0000-000000000005', (SELECT Id FROM Technologies WHERE Name = 'GPU NVIDIA RTX'), 1350, 1350, 1350, 1350, 100, 3, 'Interno', 2, 3, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000010', '40000000-0000-0000-0000-000000000005', (SELECT Id FROM Technologies WHERE Name = 'GPU NVIDIA RTX'), 900, 900, 900, 900, 100, 2, 'Externo', 2, 3, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000011', '40000000-0000-0000-0000-000000000006', (SELECT Id FROM Technologies WHERE Name = 'Ethernet 1GbE'), 420, 420, 420, 420, 100, 1, 'Interno', 2, 3, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000012', '40000000-0000-0000-0000-000000000006', (SELECT Id FROM Technologies WHERE Name = 'Ethernet 1GbE'), 780, 780, 780, 780, 100, 2, 'Externo', 2, 3, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000013', '40000000-0000-0000-0000-000000000007', (SELECT Id FROM Technologies WHERE Name = 'Ethernet 40GbE'), 2400, 2400, 2400, 2400, 100, 4, 'Interno', 6, 4, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000014', '40000000-0000-0000-0000-000000000007', (SELECT Id FROM Technologies WHERE Name = 'Ethernet 40GbE'), 2100, 2100, 2100, 2100, 100, 3, 'Externo', 6, 4, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000015', '40000000-0000-0000-0000-000000000008', (SELECT Id FROM Technologies WHERE Name = 'VPN IPsec'), 3100, 3100, 3100, 3100, 100, 5, 'Interno', 6, 4, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000016', '40000000-0000-0000-0000-000000000008', (SELECT Id FROM Technologies WHERE Name = 'VPN IPsec'), 2600, 2600, 2600, 2600, 100, 4, 'Externo', 6, 4, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000017', '40000000-0000-0000-0000-000000000009', (SELECT Id FROM Technologies WHERE Name = 'Wi-Fi 6'), 1500, 1500, 1500, 1500, 100, 3, 'Externo', 6, 4, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000018', '40000000-0000-0000-0000-000000000009', (SELECT Id FROM Technologies WHERE Name = 'Wi-Fi 6'), 1250, 1250, 1250, 1250, 100, 3, 'Interno', 6, 4, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000019', '40000000-0000-0000-0000-000000000010', (SELECT Id FROM Technologies WHERE Name = 'Online dupla conversão'), 980, 980, 980, 980, 100, 2, 'Externo', 3, 6, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000020', '40000000-0000-0000-0000-000000000010', (SELECT Id FROM Technologies WHERE Name = 'Online dupla conversão'), 760, 760, 760, 760, 100, 1, 'Interno', 3, 6, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000021', '40000000-0000-0000-0000-000000000011', (SELECT Id FROM Technologies WHERE Name = 'Monitoramento SNMP'), 690, 690, 690, 690, 100, 1, 'Interno', 3, 6, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000022', '40000000-0000-0000-0000-000000000011', (SELECT Id FROM Technologies WHERE Name = 'Monitoramento SNMP'), 840, 840, 840, 840, 100, 2, 'Externo', 3, 6, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000023', '40000000-0000-0000-0000-000000000012', (SELECT Id FROM Technologies WHERE Name = 'Rede 1GbE'), 620, 620, 620, 620, 100, 2, 'Interno', 8, 12, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000024', '40000000-0000-0000-0000-000000000012', (SELECT Id FROM Technologies WHERE Name = 'Rede 1GbE'), 3600, 3600, 3600, 3600, 100, 6, 'Externo', 8, 12, 1, now_utc, NULL),
  ('50000000-0000-0000-0000-000000000025', '40000000-0000-0000-0000-000000000009', (SELECT Id FROM Technologies WHERE Name = 'Bluetooth LE'), 1100, 1100, 1100, 1100, 100, 3, 'Interno', 6, 4, 1, now_utc, NULL)
  ON DUPLICATE KEY UPDATE EquipmentId = VALUES(EquipmentId), TechnologyId = VALUES(TechnologyId), Price = VALUES(Price),
    BasePrice = VALUES(BasePrice), FinancialPrice = VALUES(FinancialPrice), CommercialPrice = VALUES(CommercialPrice),
    CommercialWeight = VALUES(CommercialWeight), DeadlineDays = VALUES(DeadlineDays), Type = VALUES(Type),
    EngineerHours = VALUES(EngineerHours), TechnicianHours = VALUES(TechnicianHours);

  DELETE FROM ServiceRoleHours WHERE Id LIKE 'b0000000-%';
  INSERT INTO ServiceRoleHours (Id, ServiceId, Role, Hours, HourlyRate, CreatedAt, UpdatedAt) VALUES
  ('b0000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000002', 'Engenheiro', 6, 180, now_utc, NULL),
  ('b0000000-0000-0000-0000-000000000002', '50000000-0000-0000-0000-000000000002', 'Técnico', 8, 140, now_utc, NULL),
  ('b0000000-0000-0000-0000-000000000003', '50000000-0000-0000-0000-000000000015', 'Engenheiro', 12, 180, now_utc, NULL),
  ('b0000000-0000-0000-0000-000000000004', '50000000-0000-0000-0000-000000000015', 'Técnico', 6, 140, now_utc, NULL);

  INSERT INTO Laboratories (Id, Name, IsActive, CreatedAt, UpdatedAt) VALUES
  ('e0000000-0000-0000-0000-000000000001', 'Laboratório Demo - Matriz', 1, now_utc, NULL)
  ON DUPLICATE KEY UPDATE Name = VALUES(Name), IsActive = VALUES(IsActive);

  INSERT INTO CertificationBodies (Id, Name, Type, Email, Phone, IsActive, Version, CreatedAt, UpdatedAt) VALUES
  ('f0000000-0000-0000-0000-000000000001', 'OCP Exemplo Certificações', 'OCP', 'solicitacoes@ocpexemplo.com.br', '(11) 3000-1100', 1, 1, now_utc, NULL),
  ('f0000000-0000-0000-0000-000000000002', 'Instituto Exemplo de Avaliação', 'Outro', 'contato@institutoexemplo.com.br', '(21) 3000-2200', 1, 1, now_utc, NULL)
  ON DUPLICATE KEY UPDATE Name = VALUES(Name), Type = VALUES(Type), Email = VALUES(Email), Phone = VALUES(Phone), IsActive = VALUES(IsActive);

  -- Modelo da proposta (dados da empresa, textos padrão e responsáveis técnicos). Só cria se ainda não
  -- existir um: nunca sobrescreve o que o Admin já configurou. TextsJson vazio = textos padrão do sistema.
  INSERT INTO ProposalDocumentSettings (Id, LegalName, TradeName, Cnpj, StateRegistration, Address, Phone, Email, Website,
                                        Accreditation, ValidityDays, TextsJson, SignatoriesJson, UpdatedByName,
                                        CreatedAt, UpdatedAt, LogoSha256, Version)
  SELECT 'd0000000-0000-0000-0000-000000000001', 'Laboratório Demo de Metrologia Ltda', 'Laboratório Demo', '11.222.333/0001-81', '',
         'Rua Exemplo, 100 - Centro - São Paulo/SP - CEP 01000-000', '(11) 3000-0000', 'comercial@labdemo.com.br', 'labdemo.com.br',
         'Laboratório de calibração e ensaios (dados de demonstração)', 30, '',
         '[{"name":"Rafael Costa","title":"Responsável técnico","registration":"CREA 123456/SP"},{"name":"Marina Alves","title":"Gerente comercial","registration":""}]',
         'Seed', now_utc, NULL, '', 1
  FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM ProposalDocumentSettings);

  -- Linha vazia (criada ao abrir a tela do modelo sem configurar) conta como não configurada: preenche com os dados
  -- de exemplo e refaz o histórico. Um modelo já configurado (nome e CNPJ) nunca é tocado.
  DELETE v FROM EntityVersions v
    JOIN ProposalDocumentSettings s ON s.Id = v.EntityId
   WHERE v.EntityName = 'ProposalDocumentSettings' AND s.LegalName = '' AND s.Cnpj = '';
  UPDATE ProposalDocumentSettings
     SET LegalName = 'Laboratório Demo de Metrologia Ltda', TradeName = 'Laboratório Demo', Cnpj = '11.222.333/0001-81',
         Address = 'Rua Exemplo, 100 - Centro - São Paulo/SP - CEP 01000-000', Phone = '(11) 3000-0000',
         Email = 'comercial@labdemo.com.br', Website = 'labdemo.com.br',
         Accreditation = 'Laboratório de calibração e ensaios (dados de demonstração)', ValidityDays = 30,
         SignatoriesJson = '[{"name":"Rafael Costa","title":"Responsável técnico","registration":"CREA 123456/SP"},{"name":"Marina Alves","title":"Gerente comercial","registration":""}]',
         UpdatedByName = 'Seed', UpdatedAt = now_utc, Version = 1
   WHERE LegalName = '' AND Cnpj = '';

  INSERT INTO Companies (Id, Name, TradeName, Cnpj, StateRegistration, MunicipalRegistration, Email, Phone, Website, Segment,
                         ZipCode, Street, Number, Complement, District, City, State, Address, Notes, DefaultPaymentTerms, Version, CreatedAt, UpdatedAt) VALUES
  ('30000000-0000-0000-0000-000000000001', 'Atlas Energia Ltda', 'Atlas Energia', '12.345.678/0001-95', '110.042.490.114', '', 'contato@atlasenergia.com.br', '(11) 4002-1000', 'atlasenergia.com.br', 'Energia',
   '01310-100', 'Av. Paulista', '1000', '12º andar', 'Bela Vista', 'São Paulo', 'SP', '', 'Cliente estratégico: prioridade em janelas noturnas.', '30 dias após a emissão da nota fiscal', 1, now_utc, NULL),
  ('30000000-0000-0000-0000-000000000002', 'Norte Cloud Services S.A.', 'Norte Cloud', '23.456.789/0001-95', '', '', 'compras@nortecloud.com.br', '(21) 4002-2000', 'nortecloud.com.br', 'Tecnologia',
   '20011-000', 'Rua da Assembleia', '88', '', 'Centro', 'Rio de Janeiro', 'RJ', '', '', 'Boleto em 28 dias', 1, now_utc, NULL),
  ('30000000-0000-0000-0000-000000000003', 'Logix Transportes Ltda', 'Logix', '34.567.890/0001-30', '062.307.904.0081', '', 'ti@logix.com.br', '(31) 4002-3000', 'logix.com.br', 'Logística',
   '30130-000', 'Av. Amazonas', '2300', '', 'Centro', 'Belo Horizonte', 'MG', '', '', '45 dias após a emissão da nota fiscal', 1, now_utc, NULL),
  ('30000000-0000-0000-0000-000000000004', 'Hospital Viva Mais S.A.', 'Hospital Viva Mais', '45.678.901/0001-75', '', '1.234.567', 'engenharia@vivamais.com.br', '(41) 4002-4000', 'vivamais.com.br', 'Saúde',
   '80020-310', 'Rua XV de Novembro', '650', '', 'Centro', 'Curitiba', 'PR', '', 'Acesso às áreas técnicas exige agendamento com 48 h.', 'Faturamento em 30 dias, mediante empenho', 1, now_utc, NULL),
  ('30000000-0000-0000-0000-000000000005', 'Mercurio Retail Group Ltda', 'Mercurio', '56.789.012/0001-00', '096/3150843', '', 'operacoes@mercurioretail.com.br', '(51) 4002-5000', 'mercurioretail.com.br', 'Varejo',
   '90160-093', 'Av. Ipiranga', '1555', 'Bloco B', 'Azenha', 'Porto Alegre', 'RS', '', '', 'Boleto em 21 dias', 1, now_utc, NULL)
  ON DUPLICATE KEY UPDATE Name = VALUES(Name), Cnpj = VALUES(Cnpj), TradeName = VALUES(TradeName), StateRegistration = VALUES(StateRegistration),
    MunicipalRegistration = VALUES(MunicipalRegistration), Email = VALUES(Email), Phone = VALUES(Phone), Website = VALUES(Website),
    Segment = VALUES(Segment), ZipCode = VALUES(ZipCode), Street = VALUES(Street), Number = VALUES(Number),
    Complement = VALUES(Complement), District = VALUES(District), City = VALUES(City), State = VALUES(State), Notes = VALUES(Notes),
    DefaultPaymentTerms = VALUES(DefaultPaymentTerms);

  INSERT INTO Contacts (Id, CompanyId, Name, Email, Phone, Role, CreatedAt, UpdatedAt) VALUES
  ('80000000-0000-0000-0000-000000000001', '30000000-0000-0000-0000-000000000001', 'Marina Costa', 'marina.costa@atlasenergia.com.br', '(11) 98100-1001', 'Compras', now_utc, NULL),
  ('80000000-0000-0000-0000-000000000006', '30000000-0000-0000-0000-000000000001', 'Rafael Lima', 'rafael.lima@atlasenergia.com.br', '(11) 98100-1002', 'Infraestrutura', DATE_ADD(now_utc, INTERVAL 1 SECOND), NULL),
  ('80000000-0000-0000-0000-000000000002', '30000000-0000-0000-0000-000000000002', 'Paulo Nogueira', 'paulo@nortecloud.com.br', '(21) 98200-2001', 'TI', now_utc, NULL),
  ('80000000-0000-0000-0000-000000000003', '30000000-0000-0000-0000-000000000003', 'Juliana Prado', 'juliana@logix.com.br', '(31) 98300-3001', 'Infraestrutura', now_utc, NULL),
  ('80000000-0000-0000-0000-000000000004', '30000000-0000-0000-0000-000000000004', 'Carlos Menezes', 'carlos@vivamais.com.br', '(41) 98400-4001', 'Engenharia clínica', now_utc, NULL),
  ('80000000-0000-0000-0000-000000000005', '30000000-0000-0000-0000-000000000005', 'Fernanda Rocha', 'fernanda@mercurioretail.com.br', '(51) 98500-5001', 'Operações', now_utc, NULL)
  ON DUPLICATE KEY UPDATE Name = VALUES(Name), Email = VALUES(Email), Phone = VALUES(Phone), Role = VALUES(Role);

  DROP TEMPORARY TABLE IF EXISTS SeedProposal;
  DROP TEMPORARY TABLE IF EXISTS SeedTerms;
  DROP TEMPORARY TABLE IF EXISTS SeedItem;
  DROP TEMPORARY TABLE IF EXISTS SeedItemService;

  CREATE TEMPORARY TABLE SeedProposal (
    Id CHAR(36) PRIMARY KEY, Seq INT, CompanyId CHAR(36), Status VARCHAR(20), Stage VARCHAR(30),
    DaysAgo INT, DecisionAfterDays INT, Notes TEXT
  );
  -- Condições comerciais de cada proposta (idioma, entregáveis, desconto, pagamento, organismo, revisão).
  -- Entregáveis: 1 certificado de calibração, 2 certificado de ensaio, 3 selo Anatel, 4 certificado Anatel, 5 selo Inmetro.
  CREATE TEMPORARY TABLE SeedTerms (
    Id CHAR(36) PRIMARY KEY, Lang VARCHAR(20), ResLang VARCHAR(20), Deliv VARCHAR(20),
    DiscType VARCHAR(20), DiscValue DECIMAL(18,2), Pay VARCHAR(30), Inst INT, PayNotes VARCHAR(300),
    BodyId CHAR(36), BodyRef VARCHAR(200), ReqDays INT,
    Revision INT, PrevId CHAR(36), Reason VARCHAR(500), OrigDaysAgo INT
  );
  CREATE TEMPORARY TABLE SeedItem (
    Id CHAR(36) PRIMARY KEY, ProposalId CHAR(36), Ord INT, EquipmentId CHAR(36), TechnologyId CHAR(36),
    EquipmentQuantity INT, SampleQuantity INT
  );
  CREATE TEMPORARY TABLE SeedItemService (ItemId CHAR(36), ServiceId CHAR(36));

  INSERT INTO SeedProposal VALUES
  ('60000000-0000-0000-0000-000000000001',  1, '30000000-0000-0000-0000-000000000001', 'Aprovada',  'Concluida',         150, 6,  ''),
  ('60000000-0000-0000-0000-000000000002',  2, '30000000-0000-0000-0000-000000000002', 'Emitida',   'AguardandoCliente', 120, NULL, 'Aguardando aprovação do orçamento anual.'),
  ('60000000-0000-0000-0000-000000000003',  3, '30000000-0000-0000-0000-000000000003', 'Reprovada', 'EmAnalise',         118, 10, ''),
  ('60000000-0000-0000-0000-000000000004',  4, '30000000-0000-0000-0000-000000000004', 'Aprovada',  'EmExecucao',         95, 5,  'Executar fora do horário de atendimento.'),
  ('60000000-0000-0000-0000-000000000005',  5, '30000000-0000-0000-0000-000000000005', 'Emitida',   'EmAnalise',          88, NULL, ''),
  ('60000000-0000-0000-0000-000000000006',  6, '30000000-0000-0000-0000-000000000001', 'Aprovada',  'Concluida',          62, 3,  ''),
  ('60000000-0000-0000-0000-000000000007',  7, '30000000-0000-0000-0000-000000000002', 'Emitida',   'AguardandoCliente',  58, NULL, ''),
  ('60000000-0000-0000-0000-000000000008',  8, '30000000-0000-0000-0000-000000000003', 'Aprovada',  'EmExecucao',         33, 4,  ''),
  ('60000000-0000-0000-0000-000000000009',  9, '30000000-0000-0000-0000-000000000004', 'Reprovada', 'EmAnalise',          30, 7,  ''),
  ('60000000-0000-0000-0000-000000000010', 10, '30000000-0000-0000-0000-000000000005', 'Emitida',   'EmAnalise',          20, NULL, ''),
  ('60000000-0000-0000-0000-000000000011', 11, '30000000-0000-0000-0000-000000000001', 'Aprovada',  'EmAnalise',          14, 2,  ''),
  ('60000000-0000-0000-0000-000000000012', 12, '30000000-0000-0000-0000-000000000002', 'Emitida',   'EmAnalise',           9, NULL, ''),
  ('60000000-0000-0000-0000-000000000013', 13, '30000000-0000-0000-0000-000000000003', 'Aprovada',  'EmExecucao',          6, 1,  ''),
  ('60000000-0000-0000-0000-000000000014', 14, '30000000-0000-0000-0000-000000000004', 'Emitida',   'EmAnalise',           1, NULL, 'Proposta inclui o mesmo access point em duas tecnologias.'),
  ('60000000-0000-0000-0000-000000000015', 12, '30000000-0000-0000-0000-000000000002', 'Emitida',   'EmAnalise',           4, NULL, '');

  INSERT INTO SeedTerms VALUES
  ('60000000-0000-0000-0000-000000000001', 'Portugues', 'Portugues', ',1,',     'Percentual',   5, 'ConformeCadastro', NULL, '', NULL, NULL, 3,  0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000002', 'Portugues', 'Portugues', ',1,',     'Percentual',   0, 'AVista',           NULL, '', NULL, NULL, 2,  0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000003', 'Portugues', 'Portugues', ',2,',     'Valor',      500, 'Parcelado',           3, 'Entrada em 30 dias', NULL, NULL, 5, 0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000004', 'Portugues', 'Portugues', ',1,3,4,', 'Percentual',  10, 'Parcelado',           2, '', 'f0000000-0000-0000-0000-000000000001', 'SOL-2026-0142', 4, 0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000005', 'Ingles',    'Ingles',    ',1,3,',   'Percentual',   0, 'ConformeCadastro', NULL, '', NULL, NULL, 2,  0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000006', 'Portugues', 'Portugues', ',1,5,',   'Valor',      300, 'AVista',           NULL, '', NULL, NULL, 2,  0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000007', 'Portugues', 'Portugues', ',1,3,',   'Percentual',   0, 'Parcelado',           4, '', NULL, NULL, 1,  0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000008', 'Portugues', 'Ingles',    ',2,3,',   'Percentual',   3, 'ConformeCadastro', NULL, '', 'f0000000-0000-0000-0000-000000000002', 'Pedido 8841', 3, 0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000009', 'Portugues', 'Portugues', ',1,4,',   'Percentual',  15, 'AVista',           NULL, '', 'f0000000-0000-0000-0000-000000000001', 'SOL-2026-0187', 6, 0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000010', 'Portugues', 'Portugues', ',1,',     'Percentual',   0, 'Parcelado',           6, 'Primeira parcela na aprovação', NULL, '', 1, 0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000011', 'Portugues', 'Portugues', ',1,',     'Percentual',   0, 'AVista',           NULL, '', NULL, NULL, 2,  0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000012', 'Portugues', 'Portugues', ',1,3,',   'Percentual',   0, 'ConformeCadastro', NULL, '', NULL, NULL, 2,  0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000013', 'Portugues', 'Portugues', ',2,',     'Valor',      150, 'AVista',           NULL, '', NULL, NULL, 1,  0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000014', 'Portugues', 'Portugues', ',1,3,',   'Percentual',   8, 'Parcelado',           3, '', 'f0000000-0000-0000-0000-000000000001', 'SOL-2026-0231', 2, 0, NULL, '', NULL),
  ('60000000-0000-0000-0000-000000000015', 'Portugues', 'Portugues', ',1,3,',   'Percentual',   5, 'ConformeCadastro', NULL, '', NULL, NULL, 2,  1, '60000000-0000-0000-0000-000000000012',
   'Ajuste de quantidade: de 150 para 180 equipamentos, a pedido do cliente.', 9);

  INSERT INTO SeedItem VALUES
  ('c0000000-0000-0000-0000-000000000001', '60000000-0000-0000-0000-000000000001', 0, '40000000-0000-0000-0000-000000000001', 'a0000000-0000-0000-0000-000000000001', 2, 0),
  ('c0000000-0000-0000-0000-000000000002', '60000000-0000-0000-0000-000000000002', 0, '40000000-0000-0000-0000-000000000002', 'a0000000-0000-0000-0000-000000000004', 1, 1),
  ('c0000000-0000-0000-0000-000000000003', '60000000-0000-0000-0000-000000000003', 0, '40000000-0000-0000-0000-000000000003', 'a0000000-0000-0000-0000-000000000005', 3, 0),
  ('c0000000-0000-0000-0000-000000000004', '60000000-0000-0000-0000-000000000004', 0, '40000000-0000-0000-0000-000000000007', 'a0000000-0000-0000-0000-000000000010', 2, 0),
  ('c0000000-0000-0000-0000-000000000005', '60000000-0000-0000-0000-000000000004', 1, '40000000-0000-0000-0000-000000000009', 'a0000000-0000-0000-0000-000000000013', 12, 2),
  ('c0000000-0000-0000-0000-000000000006', '60000000-0000-0000-0000-000000000005', 0, '40000000-0000-0000-0000-000000000009', 'a0000000-0000-0000-0000-000000000013', 8, 1),
  ('c0000000-0000-0000-0000-000000000007', '60000000-0000-0000-0000-000000000005', 1, '40000000-0000-0000-0000-000000000010', 'a0000000-0000-0000-0000-000000000015', 2, 0),
  ('c0000000-0000-0000-0000-000000000008', '60000000-0000-0000-0000-000000000006', 0, '40000000-0000-0000-0000-000000000008', 'a0000000-0000-0000-0000-000000000012', 1, 0),
  ('c0000000-0000-0000-0000-000000000009', '60000000-0000-0000-0000-000000000007', 0, '40000000-0000-0000-0000-000000000009', 'a0000000-0000-0000-0000-000000000013', 20, 2),
  ('c0000000-0000-0000-0000-000000000010', '60000000-0000-0000-0000-000000000008', 0, '40000000-0000-0000-0000-000000000005', 'a0000000-0000-0000-0000-000000000008', 6, 1),
  ('c0000000-0000-0000-0000-000000000011', '60000000-0000-0000-0000-000000000008', 1, '40000000-0000-0000-0000-000000000007', 'a0000000-0000-0000-0000-000000000010', 1, 0),
  ('c0000000-0000-0000-0000-000000000012', '60000000-0000-0000-0000-000000000009', 0, '40000000-0000-0000-0000-000000000010', 'a0000000-0000-0000-0000-000000000015', 1, 0),
  ('c0000000-0000-0000-0000-000000000013', '60000000-0000-0000-0000-000000000010', 0, '40000000-0000-0000-0000-000000000011', 'a0000000-0000-0000-0000-000000000016', 4, 0),
  ('c0000000-0000-0000-0000-000000000014', '60000000-0000-0000-0000-000000000011', 0, '40000000-0000-0000-0000-000000000008', 'a0000000-0000-0000-0000-000000000012', 2, 0),
  ('c0000000-0000-0000-0000-000000000015', '60000000-0000-0000-0000-000000000012', 0, '40000000-0000-0000-0000-000000000004', 'a0000000-0000-0000-0000-000000000006', 150, 3),
  ('c0000000-0000-0000-0000-000000000016', '60000000-0000-0000-0000-000000000013', 0, '40000000-0000-0000-0000-000000000010', 'a0000000-0000-0000-0000-000000000015', 3, 0),
  ('c0000000-0000-0000-0000-000000000017', '60000000-0000-0000-0000-000000000014', 0, '40000000-0000-0000-0000-000000000009', 'a0000000-0000-0000-0000-000000000013', 10, 1),
  ('c0000000-0000-0000-0000-000000000018', '60000000-0000-0000-0000-000000000014', 1, '40000000-0000-0000-0000-000000000009', 'a0000000-0000-0000-0000-000000000014', 10, 1),
  ('c0000000-0000-0000-0000-000000000019', '60000000-0000-0000-0000-000000000014', 2, '40000000-0000-0000-0000-000000000006', 'a0000000-0000-0000-0000-000000000009', 25, 0),
  ('c0000000-0000-0000-0000-000000000020', '60000000-0000-0000-0000-000000000015', 0, '40000000-0000-0000-0000-000000000004', 'a0000000-0000-0000-0000-000000000006', 180, 3);

  INSERT INTO SeedItemService VALUES
  ('c0000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000001'),
  ('c0000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000002'),
  ('c0000000-0000-0000-0000-000000000002', '50000000-0000-0000-0000-000000000003'),
  ('c0000000-0000-0000-0000-000000000002', '50000000-0000-0000-0000-000000000004'),
  ('c0000000-0000-0000-0000-000000000003', '50000000-0000-0000-0000-000000000005'),
  ('c0000000-0000-0000-0000-000000000003', '50000000-0000-0000-0000-000000000006'),
  ('c0000000-0000-0000-0000-000000000004', '50000000-0000-0000-0000-000000000013'),
  ('c0000000-0000-0000-0000-000000000004', '50000000-0000-0000-0000-000000000014'),
  ('c0000000-0000-0000-0000-000000000005', '50000000-0000-0000-0000-000000000017'),
  ('c0000000-0000-0000-0000-000000000005', '50000000-0000-0000-0000-000000000018'),
  ('c0000000-0000-0000-0000-000000000006', '50000000-0000-0000-0000-000000000018'),
  ('c0000000-0000-0000-0000-000000000007', '50000000-0000-0000-0000-000000000019'),
  ('c0000000-0000-0000-0000-000000000007', '50000000-0000-0000-0000-000000000020'),
  ('c0000000-0000-0000-0000-000000000008', '50000000-0000-0000-0000-000000000015'),
  ('c0000000-0000-0000-0000-000000000008', '50000000-0000-0000-0000-000000000016'),
  ('c0000000-0000-0000-0000-000000000009', '50000000-0000-0000-0000-000000000017'),
  ('c0000000-0000-0000-0000-000000000009', '50000000-0000-0000-0000-000000000018'),
  ('c0000000-0000-0000-0000-000000000010', '50000000-0000-0000-0000-000000000009'),
  ('c0000000-0000-0000-0000-000000000010', '50000000-0000-0000-0000-000000000010'),
  ('c0000000-0000-0000-0000-000000000011', '50000000-0000-0000-0000-000000000014'),
  ('c0000000-0000-0000-0000-000000000012', '50000000-0000-0000-0000-000000000019'),
  ('c0000000-0000-0000-0000-000000000012', '50000000-0000-0000-0000-000000000020'),
  ('c0000000-0000-0000-0000-000000000013', '50000000-0000-0000-0000-000000000021'),
  ('c0000000-0000-0000-0000-000000000013', '50000000-0000-0000-0000-000000000022'),
  ('c0000000-0000-0000-0000-000000000014', '50000000-0000-0000-0000-000000000015'),
  ('c0000000-0000-0000-0000-000000000015', '50000000-0000-0000-0000-000000000007'),
  ('c0000000-0000-0000-0000-000000000015', '50000000-0000-0000-0000-000000000008'),
  ('c0000000-0000-0000-0000-000000000016', '50000000-0000-0000-0000-000000000019'),
  ('c0000000-0000-0000-0000-000000000017', '50000000-0000-0000-0000-000000000017'),
  ('c0000000-0000-0000-0000-000000000018', '50000000-0000-0000-0000-000000000025'),
  ('c0000000-0000-0000-0000-000000000019', '50000000-0000-0000-0000-000000000011'),
  ('c0000000-0000-0000-0000-000000000019', '50000000-0000-0000-0000-000000000012'),
  ('c0000000-0000-0000-0000-000000000020', '50000000-0000-0000-0000-000000000007'),
  ('c0000000-0000-0000-0000-000000000020', '50000000-0000-0000-0000-000000000008');

  INSERT INTO Proposals (
    Id, CompanyId, UserId, Code, Revision, Status, Stage, TotalPrice, Notes, RevisionReason,
    ClientName, ClientTradeName, ClientCnpj, ClientStateRegistration, ClientMunicipalRegistration,
    ClientEmail, ClientPhone, ClientFullAddress, ClientCity, ClientState, ClientVersion,
    ContactId, ContactName, ContactEmail, ContactPhone, ContactRole,
    TotalEquipmentQuantity, TotalSampleQuantity, MaxDeadlineDays, CreatedAt, UpdatedAt,
    PreviousRevisionId, OriginalIssuedAt, Language, ResultLanguage, RequestedAt, DeliverableCodes,
    DiscountType, DiscountValue, PaymentMethod, Installments, PaymentNotes, PaymentTermsText,
    LaboratoryId, LaboratoryName,
    CertificationBodyId, CertificationBodyName, CertificationBodyKind, CertificationBodyContactName,
    CertificationBodyContactEmail, CertificationBodyContactPhone, CertificationBodyReference)
  SELECT
    sp.Id, c.Id, owner_id,
    CONCAT('v', YEAR(now_utc), '-', LPAD(sp.Seq, 4, '0'), '-serv-crv'), st.Revision, sp.Status, sp.Stage, 0, sp.Notes, st.Reason,
    c.Name, c.TradeName, c.Cnpj, c.StateRegistration, c.MunicipalRegistration,
    c.Email, c.Phone,
    CONCAT_WS(' - ', CONCAT_WS(', ', c.Street, c.Number, NULLIF(c.Complement, '')), c.District,
              CONCAT(c.City, '/', c.State), CONCAT('CEP ', c.ZipCode)),
    c.City, c.State, c.Version,
    ct.Id, ct.Name, ct.Email, ct.Phone, ct.Role,
    0, 0, 0,
    DATE_SUB(now_utc, INTERVAL sp.DaysAgo DAY), NULL,
    st.PrevId, DATE_SUB(now_utc, INTERVAL COALESCE(st.OrigDaysAgo, sp.DaysAgo) DAY), st.Lang, st.ResLang,
    DATE(DATE_SUB(now_utc, INTERVAL sp.DaysAgo + st.ReqDays DAY)), st.Deliv,
    st.DiscType, st.DiscValue, st.Pay, st.Inst, st.PayNotes,
    CONCAT(
      CASE st.Pay WHEN 'AVista' THEN 'À vista'
                  WHEN 'Parcelado' THEN CONCAT('Parcelado em ', st.Inst, ' vezes')
                  ELSE c.DefaultPaymentTerms END,
      IF(st.PayNotes = '', '', CONCAT(' · ', st.PayNotes))),
    lab.Id, lab.Name,
    cb.Id, COALESCE(cb.Name, ''), cb.Type, IF(cb.Id IS NULL, '', 'Equipe de certificação'),
    COALESCE(cb.Email, ''), COALESCE(cb.Phone, ''), COALESCE(st.BodyRef, '')
  FROM SeedProposal sp
  JOIN SeedTerms st ON st.Id = sp.Id
  JOIN Laboratories lab ON lab.Id = 'e0000000-0000-0000-0000-000000000001'
  LEFT JOIN CertificationBodies cb ON cb.Id = st.BodyId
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
    '00000000-0000-0000-0000-000000000000', 0, '', '',
    0, 0, si.EquipmentQuantity, si.SampleQuantity, 0, p.CreatedAt, NULL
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
    CONCAT(IF(e.Type = 'Calibracao', 'Calibração', 'Ensaio'), ' de ', tc.Name, ' — ', e.Name), s.Type,
    IF(e.IsAccredited = 1, 'Acreditado', NULL), s.DeadlineDays,
    s.Price, s.BasePrice, s.FinancialPrice, s.CommercialPrice, s.CommercialWeight,
    i.EquipmentQuantity, ROUND(s.Price * i.EquipmentQuantity, 2),
    COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('Role', r.Role, 'Hours', r.Hours, 'HourlyRate', r.HourlyRate,
                                               'BasePrice', ROUND(r.Hours * r.HourlyRate, 2)))
              FROM ServiceRoleHours r WHERE r.ServiceId = s.Id), JSON_ARRAY()),
    i.CreatedAt, NULL
  FROM SeedItemService sis
  JOIN ProposalItems i ON i.Id = sis.ItemId
  JOIN Services s ON s.Id = sis.ServiceId
  JOIN Equipments e ON e.Id = s.EquipmentId
  JOIN Technologies tc ON tc.Id = s.TechnologyId;

  UPDATE ProposalItems i
  SET i.Subtotal = (SELECT COALESCE(SUM(ps.LineTotal), 0) FROM ProposalServices ps WHERE ps.ProposalItemId = i.Id),
      i.EngineerHours = (SELECT COALESCE(SUM(s.EngineerHours), 0) FROM ProposalServices ps JOIN Services s ON s.Id = ps.ServiceId WHERE ps.ProposalItemId = i.Id),
      i.TechnicianHours = (SELECT COALESCE(SUM(s.TechnicianHours), 0) FROM ProposalServices ps JOIN Services s ON s.Id = ps.ServiceId WHERE ps.ProposalItemId = i.Id)
  WHERE i.ProposalId LIKE '60000000-%';

  -- Selo Anatel automático: proposta com equipamento acreditado recebe a classificação; o entregável "Selo Anatel" (3)
  -- já vem nas condições comerciais acima exatamente dessas propostas.
  UPDATE Proposals p
  SET p.NatelClassification = 'Acreditado'
  WHERE p.Id LIKE '60000000-%'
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

  -- Valor interno/subcontratado por tipo de serviço, desconto e valor final: as mesmas contas do sistema.
  UPDATE Proposals p
  SET p.InternalValue = COALESCE((SELECT SUM(ps.LineTotal) FROM ProposalServices ps WHERE ps.ProposalId = p.Id AND ps.Type = 'Interno'), 0),
      p.SubcontractedValue = COALESCE((SELECT SUM(ps.LineTotal) FROM ProposalServices ps WHERE ps.ProposalId = p.Id AND ps.Type = 'Externo'), 0),
      p.DiscountAmount = IF(p.DiscountType = 'Percentual', ROUND(p.TotalPrice * p.DiscountValue / 100, 2), LEAST(p.DiscountValue, p.TotalPrice)),
      p.FinalPrice = p.TotalPrice - p.DiscountAmount
  WHERE p.Id LIKE '60000000-%';

  -- A revisão antiga fica substituída pela nova (a atual é a Rev.01).
  UPDATE Proposals old
  JOIN Proposals cur ON cur.PreviousRevisionId = old.Id
  SET old.SupersededByProposalId = cur.Id, old.SupersededAt = cur.CreatedAt
  WHERE old.Id LIKE '60000000-%';

  UPDATE Proposals p
  SET p.ExpectedDeliveryAt = DATE_ADD(p.ApprovedAt, INTERVAL p.MaxDeadlineDays DAY)
  WHERE p.Id LIKE '60000000-%' AND p.ApprovedAt IS NOT NULL;

  INSERT INTO ProposalEvents (Id, ProposalId, Type, FromValue, ToValue, UserId, UserName, CreatedAt, UpdatedAt)
  SELECT UUID(), p.Id, 'Created', NULL, CONCAT(p.Code, ' Rev.00'), owner_id, u.Name, p.CreatedAt, NULL
  FROM Proposals p JOIN Users u ON u.Id = owner_id
  WHERE p.Id LIKE '60000000-%' AND p.Revision = 0;

  INSERT INTO ProposalEvents (Id, ProposalId, Type, FromValue, ToValue, UserId, UserName, CreatedAt, UpdatedAt)
  SELECT UUID(), p.Id, 'Revised', CONCAT('Rev.', LPAD(p.Revision - 1, 2, '0')), CONCAT('Rev.', LPAD(p.Revision, 2, '0')),
         owner_id, u.Name, p.CreatedAt, NULL
  FROM Proposals p JOIN Users u ON u.Id = owner_id
  WHERE p.Id LIKE '60000000-%' AND p.Revision > 0;

  INSERT INTO ProposalEvents (Id, ProposalId, Type, FromValue, ToValue, UserId, UserName, CreatedAt, UpdatedAt)
  SELECT UUID(), p.Id, 'StatusChanged', '1', IF(p.Status = 'Aprovada', '2', '3'), NULL,
         CONCAT('Cliente (', p.ContactName, ')'), p.DecidedAt, NULL
  FROM Proposals p
  WHERE p.Id LIKE '60000000-%' AND p.DecidedAt IS NOT NULL;

  INSERT INTO ProposalEvents (Id, ProposalId, Type, FromValue, ToValue, UserId, UserName, CreatedAt, UpdatedAt)
  SELECT UUID(), p.Id, 'StageChanged', '1',
         CASE p.Stage WHEN 'AguardandoCliente' THEN '2' WHEN 'EmExecucao' THEN '3' WHEN 'Concluida' THEN '4' END,
         owner_id, u.Name, DATE_ADD(COALESCE(p.DecidedAt, p.CreatedAt), INTERVAL 1 DAY), NULL
  FROM Proposals p JOIN Users u ON u.Id = owner_id
  WHERE p.Id LIKE '60000000-%' AND p.Stage <> 'EmAnalise';

  INSERT INTO ProposalSequences (Year, LastSequence, Version) VALUES (YEAR(now_utc), 14, 0)
  ON DUPLICATE KEY UPDATE LastSequence = GREATEST(LastSequence, 14);

  COMMIT;

  DROP TEMPORARY TABLE IF EXISTS SeedProposal;
  DROP TEMPORARY TABLE IF EXISTS SeedTerms;
  DROP TEMPORARY TABLE IF EXISTS SeedItem;
  DROP TEMPORARY TABLE IF EXISTS SeedItemService;
END //

DELIMITER ;

CALL SeedDemoData();
DROP PROCEDURE IF EXISTS SeedDemoData;
