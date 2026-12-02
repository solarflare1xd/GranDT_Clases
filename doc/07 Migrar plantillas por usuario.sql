-- Migra una base existente desde Usuario.IdPlantilla a Plantilla.Email.
-- Conserva el propietario actual de cada plantilla.

ALTER TABLE Plantilla
    ADD COLUMN Email VARCHAR(100) NULL AFTER Presupuesto;

UPDATE Plantilla p
INNER JOIN Usuario u ON u.IdPlantilla = p.IdPlantilla
SET p.Email = u.Email;

ALTER TABLE Usuario
    DROP FOREIGN KEY FK_Usuario_Plantilla,
    DROP INDEX IdPlantilla,
    DROP COLUMN IdPlantilla;

ALTER TABLE Plantilla
    ADD CONSTRAINT FK_Plantilla_Usuario
    FOREIGN KEY (Email) REFERENCES Usuario(Email) ON DELETE SET NULL;
