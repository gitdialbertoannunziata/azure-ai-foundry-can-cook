-- ================================================================
-- Script di inserimento dati per Global Azure 2026
-- ================================================================

-- Pulizia tabelle (se necessario)
-- DELETE FROM UserSessions;
-- DELETE FROM Sessions;
-- DELETE FROM Speakers;

-- ================================================================
-- INSERIMENTO SPEAKERS
-- ================================================================

SET IDENTITY_INSERT Speakers ON;

INSERT INTO Speakers (Id, Name, Photo) VALUES
(1, 'Marco Rocca', NULL),
(2, 'Giulio Sciarappa', NULL),
(3, 'Andrea Ceroni', NULL),
(4, 'Giulia Spinetti', NULL),
(5, 'Pietro Visentin', NULL),
(6, 'Francesco Facco', NULL),
(7, 'Davide Salsi', NULL),
(8, 'Mario Serra', NULL),
(9, 'Robert Przybylski', NULL),
(10, 'Luca Torresi', NULL),
(11, 'Marco Passanisi', NULL),
(12, 'Rauno De Pasquale', NULL),
(13, 'Davide Bellone', NULL),
(14, 'Emanuele Ciminaghi', NULL),
(15, 'Paolo Ranzani', NULL),
(16, 'Leonardo Rizzi', NULL),
(17, 'Antonio Buonaiuto', NULL),
(18, 'Lorenzo Grasseni', NULL),
(19, 'Michele Sensalari', NULL),
(20, 'Nino Crudele', NULL),
(21, 'Fabio Santini', NULL),
(22, 'Alessandro Dellavedova', NULL);

SET IDENTITY_INSERT Speakers OFF;

-- ================================================================
-- INSERIMENTO SESSIONS
-- ================================================================

SET IDENTITY_INSERT Sessions ON;

INSERT INTO Sessions (Id, Name, SpeakerId) VALUES
(1110599, 'The Agent Creation Playbook: From Agent Builder to Copilot Studio without secrets!!', 1),
(1111947, 'Agentic Cloud Ops: come Azure Copilot trasforma la gestione del cloud', 2),
(1116845, 'Orchestrate Azure Container Apps with the Durable Task Scheduler', 3),
(1117858, 'Secure Hybrid Identity', 4),
(1118862, 'Microsoft 365 security blueprint from the field', 5),
(1119782, 'Gestione moderna dei device Windows: cloud-native, sicurezza e AI per la modernizzazione dell''IT', 7),
(1120323, 'Entra ID Security as Code: Automating Identity Protection', 9),
(1121304, 'Un Cloud Engineer e GitHub Copilot: la mia esperienza sul campo dopo due anni', 10),
(1125854, 'Abbiamo Microsoft Security Copilot… e adesso?', 11),
(1126411, 'Sovranità Digitale su Azure: Strategie Architetturali tra Cloud-Native e l''Incognita del Lock-in', 12),
(1126775, 'Il castello é in allerta: Notifiche e Workbook tra le mura di Azure', 13),
(1127080, 'Il Cloud ha un prezzo (ma decidi tu quale): Le basi del Cost Management in Azure.', 14),
(1130020, 'Strategie di CI/CD in Microsoft Fabric', 15),
(1131615, 'Azure IoT Operations', 16),
(1131618, 'Inside the Packets: Mastering Azure Networking Troubleshooting', 17),
(1131690, 'Proteggere con Microsoft Defender for Cloud le istanze SQL ovunque si trovino.', 18),
(1139622, 'Da 1.8M€ a Zero Visibility: Purple Teaming Data-Driven per Microsoft Security Stack', 20),
(1139650, 'AI Assistant coding', 21),
(1139689, 'Riduzione costi, data anti-gravity e geo-distribuzione del dato: una tripletta (im)possibile?', 22);

SET IDENTITY_INSERT Sessions OFF;

-- ================================================================
-- VERIFICA DATI INSERITI
-- ================================================================

SELECT COUNT(*) AS TotaleSpeakers FROM Speakers;
SELECT COUNT(*) AS TotaleSessions FROM Sessions;

SELECT s.Id, s.Name, sp.Name AS Speaker
FROM Sessions s
INNER JOIN Speakers sp ON s.SpeakerId = sp.Id
ORDER BY s.Id;
