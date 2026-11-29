USE master;
GO

IF EXISTS (SELECT name FROM sys.databases WHERE name = N'InnovaStoreDB')
BEGIN
    ALTER DATABASE InnovaStoreDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE InnovaStoreDB;
END
GO

CREATE DATABASE InnovaStoreDB;
GO

USE InnovaStoreDB;
GO

-- 1. FORMULARIO BÁSICO: MARCAS
CREATE TABLE Marcas (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Nombre NVARCHAR(80) NOT NULL,
    PaisOrigen NVARCHAR(80) NOT NULL,
    Descripcion NVARCHAR(200) NULL,
    Activo BIT NOT NULL DEFAULT 1
);
GO

-- 2. FORMULARIO BÁSICO: TELÉFONOS (INVENTARIO)
CREATE TABLE Telefonos (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Marca NVARCHAR(100) NOT NULL,
    Modelo NVARCHAR(100) NOT NULL,
    Almacenamiento NVARCHAR(50) NOT NULL,
    Precio DECIMAL(18,2) NOT NULL,
    Stock INT NOT NULL,
    ImagenUrl NVARCHAR(MAX) NULL,
    Activo BIT NOT NULL DEFAULT 1
);
GO

-- 3. FORMULARIO BÁSICO: EMPLEADOS
CREATE TABLE Empleados (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    NombreCompleto NVARCHAR(150) NOT NULL,
    Cargo NVARCHAR(100) NOT NULL,
    SalarioBase DECIMAL(18,2) NOT NULL,
    Bonos DECIMAL(18,2) NOT NULL DEFAULT 0,
    Deducciones DECIMAL(18,2) NOT NULL DEFAULT 0,
    Activo BIT NOT NULL DEFAULT 1
);
GO

-- 4. FORMULARIO BÁSICO: CLIENTES
CREATE TABLE Clientes (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    NombreCompleto NVARCHAR(150) NOT NULL,
    DUI NVARCHAR(15) NOT NULL,
    Telefono NVARCHAR(20) NOT NULL,
    Correo NVARCHAR(120) NULL,
    Activo BIT NOT NULL DEFAULT 1
);
GO

-- 5. FORMULARIO BÁSICO: PROVEEDORES
CREATE TABLE Proveedores (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    NombreEmpresa NVARCHAR(150) NOT NULL,
    Contacto NVARCHAR(120) NOT NULL,
    NIT NVARCHAR(25) NOT NULL,
    Telefono NVARCHAR(20) NOT NULL,
    Correo NVARCHAR(120) NULL,
    Activo BIT NOT NULL DEFAULT 1
);
GO

-- 6. FORMULARIO INTERMEDIO: VENTAS
CREATE TABLE Ventas (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TelefonoId INT NOT NULL,
    EmpleadoId INT NOT NULL,
    ClienteId INT NULL,
    Cantidad INT NOT NULL,
    PrecioUnitario DECIMAL(18,2) NOT NULL,
    Total DECIMAL(18,2) NOT NULL,
    FechaVenta DATETIME NOT NULL DEFAULT GETDATE(),
    Anulada BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Ventas_Telefonos FOREIGN KEY (TelefonoId) REFERENCES Telefonos(Id),
    CONSTRAINT FK_Ventas_Empleados FOREIGN KEY (EmpleadoId) REFERENCES Empleados(Id),
    CONSTRAINT FK_Ventas_Clientes FOREIGN KEY (ClienteId) REFERENCES Clientes(Id)
);
GO

-- 7. FORMULARIO INTERMEDIO: COMPRAS A PROVEEDOR (ABASTECIMIENTO)
CREATE TABLE Compras (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ProveedorId INT NOT NULL,
    TelefonoId INT NOT NULL,
    Cantidad INT NOT NULL,
    CostoUnitario DECIMAL(18,2) NOT NULL,
    TotalCompra DECIMAL(18,2) NOT NULL,
    NumeroFactura NVARCHAR(50) NOT NULL,
    FechaCompra DATETIME NOT NULL DEFAULT GETDATE(),
    Anulada BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Compras_Proveedores FOREIGN KEY (ProveedorId) REFERENCES Proveedores(Id),
    CONSTRAINT FK_Compras_Telefonos FOREIGN KEY (TelefonoId) REFERENCES Telefonos(Id)
);
GO

-- 8. FORMULARIO INTERMEDIO: GARANTÍAS Y SOPORTE TÉCNICO
CREATE TABLE Garantias (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    ClienteId INT NOT NULL,
    TelefonoId INT NOT NULL,
    EmpleadoId INT NOT NULL,
    NumeroSerieIMEI NVARCHAR(30) NOT NULL,
    DescripcionFalla NVARCHAR(250) NOT NULL,
    DiagnosticoTecnico NVARCHAR(250) NULL,
    Estado NVARCHAR(40) NOT NULL DEFAULT 'En Revisión',
    FechaIngreso DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Garantias_Clientes FOREIGN KEY (ClienteId) REFERENCES Clientes(Id),
    CONSTRAINT FK_Garantias_Telefonos FOREIGN KEY (TelefonoId) REFERENCES Telefonos(Id),
    CONSTRAINT FK_Garantias_Empleados FOREIGN KEY (EmpleadoId) REFERENCES Empleados(Id)
);
GO

-- DATOS INICIALES
INSERT INTO Marcas (Nombre, PaisOrigen, Descripcion) VALUES
('Apple', 'Estados Unidos', 'Dispositivos gama alta iOS'),
('Samsung', 'Corea del Sur', 'Serie Galaxy S y gama media-alta Android'),
('Xiaomi', 'China', 'Serie Redmi Note y gama calidad-precio');

INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Apple', 'iPhone 16 Pro', '256 GB', 1199.00, 10, 'https://store.storeimages.cdn-apple.com/4982/as-images.apple.com/is/iphone-16-pro-finish-select-202409-6-3inch-naturaltitanium?wid=400&fmt=png-alpha', 1),
('Samsung', 'Galaxy S24 Ultra', '512 GB', 1299.00, 8, 'https://images.samsung.com/is/image/samsung/p6pim/latin/2401/gallery/latin-galaxy-s24-s928-sm-s928bztpgto-thumb-539573275', 1),
('Xiaomi', 'Redmi Note 13 Pro+', '256 GB', 420.00, 4, 'https://i02.appmifile.com/mi-com-product/fly-birds/redmi-note-13-pro-plus-5g/pc/img1.png', 1);

INSERT INTO Empleados (NombreCompleto, Cargo, SalarioBase, Bonos, Deducciones, Activo) VALUES
('Carlos Mendoza', 'Vendedor Senior', 450.00, 0.00, 25.00, 1),
('Andrea López', 'Asesora de Ventas', 400.00, 0.00, 20.00, 1),
('Roberto Gómez', 'Técnico de Soporte', 480.00, 15.00, 30.00, 1);

INSERT INTO Clientes (NombreCompleto, DUI, Telefono, Correo, Activo) VALUES
('María José Hernández', '05487912-3', '7845-1230', 'maria.hernandez@gmail.com', 1),
('Luis Fernando Castro', '04129876-5', '7210-9845', 'lcastro@outlook.com', 1);

INSERT INTO Proveedores (NombreEmpresa, Contacto, NIT, Telefono, Correo, Activo) VALUES
('Distribuidora Tech El Salvador', 'Ing. Fernando Ruiz', '0614-150398-102-4', '2245-8900', 'ventas@techsv.com', 1),
('Global Mobile Importaciones', 'Lic. Sofía Martínez', '0614-220805-104-1', '2661-4420', 'pedidos@globalmobile.sv', 1);

INSERT INTO Ventas (TelefonoId, EmpleadoId, ClienteId, Cantidad, PrecioUnitario, Total, FechaVenta, Anulada) VALUES
(1, 1, 1, 1, 1199.00, 1199.00, GETDATE(), 0);

INSERT INTO Compras (ProveedorId, TelefonoId, Cantidad, CostoUnitario, TotalCompra, NumeroFactura, FechaCompra, Anulada) VALUES
(1, 1, 5, 950.00, 4750.00, 'FAC-2026-001', GETDATE(), 0);

INSERT INTO Garantias (ClienteId, TelefonoId, EmpleadoId, NumeroSerieIMEI, DescripcionFalla, DiagnosticoTecnico, Estado, FechaIngreso) VALUES
(1, 1, 3, '356984102548963', 'Calentamiento al usar carga rápida', 'Actualización de firmware y calibración de batería', 'Reparado', GETDATE());
GO
USE InnovaStoreDB;
GO

-- 1. MOTOROLA (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Motorola', 'Razr 60 Ultra', '512 GB', 1149.00, 5, '', 1),
('Motorola', 'Edge 60 Pro', '512 GB', 699.00, 8, '', 1),
('Motorola', 'Edge 50 Ultra', '512 GB', 849.00, 6, '', 1),
('Motorola', 'Edge 50 Fusion', '256 GB', 349.00, 14, '', 1),
('Motorola', 'Moto G85 5G', '256 GB', 279.00, 18, '', 1),
('Motorola', 'Moto G55 5G', '128 GB', 215.00, 22, '', 1);
GO

-- 2. GOOGLE (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Google', 'Pixel 10 Pro XL', '512 GB', 1249.00, 5, '', 1),
('Google', 'Pixel 10 Pro', '256 GB', 1049.00, 7, '', 1),
('Google', 'Pixel 10', '128 GB', 829.00, 9, '', 1),
('Google', 'Pixel 9 Pro Fold', '512 GB', 1699.00, 3, '', 1),
('Google', 'Pixel 9', '128 GB', 729.00, 11, '', 1),
('Google', 'Pixel 9a', '128 GB', 499.00, 15, '', 1);
GO

-- 3. HONOR (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Honor', 'Magic7 Pro', '512 GB', 1199.00, 6, '', 1),
('Honor', 'Magic V3', '512 GB', 1599.00, 4, '', 1),
('Honor', 'Honor 200 Pro', '512 GB', 649.00, 9, '', 1),
('Honor', 'Honor 200', '256 GB', 449.00, 13, '', 1),
('Honor', 'Honor Magic7 Lite', '256 GB', 349.00, 17, '', 1),
('Honor', 'Honor X9c 5G', '256 GB', 319.00, 20, '', 1);
GO

-- 4. HUAWEI (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Huawei', 'Pura 80 Ultra', '512 GB', 1349.00, 4, '', 1),
('Huawei', 'Pura 70 Pro', '512 GB', 999.00, 6, '', 1),
('Huawei', 'Mate XT Ultimate', '512 GB', 2199.00, 2, '', 1),
('Huawei', 'Mate 70 Pro', '512 GB', 1099.00, 5, '', 1),
('Huawei', 'Nova 13 Pro', '512 GB', 549.00, 10, '', 1),
('Huawei', 'Nova 12s', '256 GB', 369.00, 14, '', 1);
GO

-- 5. ONEPLUS (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('OnePlus', 'OnePlus 13', '512 GB', 949.00, 7, '', 1),
('OnePlus', 'OnePlus 13R', '256 GB', 599.00, 10, '', 1),
('OnePlus', 'OnePlus Open', '512 GB', 1499.00, 3, '', 1),
('OnePlus', 'OnePlus 12', '256 GB', 749.00, 8, '', 1),
('OnePlus', 'OnePlus Nord 4', '256 GB', 449.00, 14, '', 1),
('OnePlus', 'OnePlus Nord CE 4 Lite', '256 GB', 279.00, 19, '', 1);
GO

-- 6. OPPO (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('OPPO', 'Find X8 Pro', '512 GB', 1099.00, 5, '', 1),
('OPPO', 'Find N3 Flip', '256 GB', 899.00, 4, '', 1),
('OPPO', 'Reno 13 Pro 5G', '512 GB', 629.00, 9, '', 1),
('OPPO', 'Reno 13 5G', '256 GB', 469.00, 12, '', 1),
('OPPO', 'Reno 12F 5G', '256 GB', 319.00, 16, '', 1),
('OPPO', 'OPPO A60', '256 GB', 219.00, 22, '', 1);
GO

-- 7. REALME (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Realme', 'Realme GT 7 Pro', '512 GB', 799.00, 7, '', 1),
('Realme', 'Realme GT 6', '256 GB', 549.00, 10, '', 1),
('Realme', 'Realme 14 Pro+ 5G', '512 GB', 429.00, 13, '', 1),
('Realme', 'Realme 13 Pro 5G', '256 GB', 359.00, 15, '', 1),
('Realme', 'Realme 12+ 5G', '256 GB', 289.00, 18, '', 1),
('Realme', 'Realme C67', '256 GB', 199.00, 24, '', 1);
GO

-- 8. VIVO (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Vivo', 'Vivo X200 Pro', '512 GB', 1149.00, 5, '', 1),
('Vivo', 'Vivo X100 Pro', '512 GB', 899.00, 6, '', 1),
('Vivo', 'Vivo V40 Pro', '512 GB', 649.00, 9, '', 1),
('Vivo', 'Vivo V40 5G', '256 GB', 479.00, 12, '', 1),
('Vivo', 'Vivo V30 Lite 5G', '256 GB', 319.00, 16, '', 1),
('Vivo', 'Vivo Y28', '256 GB', 209.00, 21, '', 1);
GO

-- 9. NOTHING (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Nothing', 'Nothing Phone (3)', '512 GB', 749.00, 7, '', 1),
('Nothing', 'Nothing Phone (2)', '256 GB', 579.00, 8, '', 1),
('Nothing', 'Nothing Phone (3a) Pro', '256 GB', 449.00, 11, '', 1),
('Nothing', 'Nothing Phone (3a)', '128 GB', 369.00, 14, '', 1),
('Nothing', 'Nothing Phone (2a) Plus', '256 GB', 389.00, 12, '', 1),
('Nothing', 'CMF Phone 1', '128 GB', 229.00, 18, '', 1);
GO

-- 10. ASUS (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Asus', 'ROG Phone 9 Pro', '512 GB', 1299.00, 4, '', 1),
('Asus', 'ROG Phone 9', '256 GB', 1049.00, 6, '', 1),
('Asus', 'ROG Phone 8 Pro', '512 GB', 1099.00, 5, '', 1),
('Asus', 'Zenfone 12 Ultra', '512 GB', 999.00, 6, '', 1),
('Asus', 'Zenfone 11 Ultra', '256 GB', 849.00, 7, '', 1),
('Asus', 'Zenfone 10', '256 GB', 679.00, 8, '', 1);
GO

-- 11. SONY (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Sony', 'Xperia 1 VII', '512 GB', 1399.00, 3, '', 1),
('Sony', 'Xperia 1 VI', '256 GB', 1199.00, 4, '', 1),
('Sony', 'Xperia 5 V', '256 GB', 899.00, 5, '', 1),
('Sony', 'Xperia 10 VI', '128 GB', 399.00, 10, '', 1),
('Sony', 'Xperia 10 V', '128 GB', 339.00, 11, '', 1),
('Sony', 'Xperia Pro-I', '512 GB', 1249.00, 2, '', 1);
GO

-- 12. INFINIX (6)
INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo) VALUES
('Infinix', 'Infinix GT 20 Pro', '256 GB', 329.00, 14, '', 1),
('Infinix', 'Infinix Zero 40 5G', '512 GB', 379.00, 11, '', 1),
('Infinix', 'Infinix Note 40 Pro+ 5G', '256 GB', 299.00, 16, '', 1),
('Infinix', 'Infinix Note 40 Pro', '256 GB', 249.00, 18, '', 1),
('Infinix', 'Infinix Hot 50 Pro+', '256 GB', 209.00, 22, '', 1),
('Infinix', 'Infinix Smart 9', '128 GB', 135.00, 26, '', 1);
GO
USE InnovaStoreDB;
GO

IF NOT EXISTS (SELECT 1 FROM Marcas WHERE Nombre = 'Apple')
BEGIN
    INSERT INTO Marcas (Nombre, PaisOrigen, Descripcion, Activo)
    VALUES ('Apple', 'Estados Unidos', 'Dispositivos gama alta iOS', 1);
END
GO

INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo)
SELECT v.Marca, v.Modelo, v.Almacenamiento, v.Precio, v.Stock, v.ImagenUrl, 1
FROM (VALUES
    ('Apple', 'iPhone 17 Pro Max', '512 GB', 1449.00, 6, ''),
    ('Apple', 'iPhone 17 Pro',     '256 GB', 1249.00, 8, ''),
    ('Apple', 'iPhone 17',         '128 GB',  949.00, 12, ''),
    ('Apple', 'iPhone 16 Plus',    '256 GB', 1049.00, 9, ''),
    ('Apple', 'iPhone 15 Pro',     '256 GB',  999.00, 6, ''),
    ('Apple', 'iPhone 14',         '128 GB',  629.00, 12, '')
) AS v(Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl)
WHERE NOT EXISTS (
    SELECT 1 FROM Telefonos t WHERE t.Marca = v.Marca AND t.Modelo = v.Modelo AND t.Activo = 1
);
GO

USE InnovaStoreDB;
GO

WITH MarcasDesc (Nombre, PaisOrigen, Descripcion) AS (
    SELECT * FROM (VALUES
        ('Apple',    'Estados Unidos', 'Dispositivos gama alta iOS, serie iPhone y ecosistema premium.'),
        ('Samsung',  'Corea del Sur',  'Linea Galaxy S, plegables Z y familia Galaxy A para gama alta, media y entrada.'),
        ('Xiaomi',   'China',          'Equipos serie Xiaomi, Redmi Note y POCO con alta relacion calidad-precio.'),
        ('Motorola', 'Estados Unidos', 'Serie Edge, plegables Razr y familia Moto G con Android limpio y carga rapida.'),
        ('Google',   'Estados Unidos', 'Dispositivos Pixel con Android puro, actualizaciones rapidas y fotografia computacional.'),
        ('Honor',    'China',          'Serie Magic, Honor 200 y gama media enfocada en pantalla, bateria y resistencia.'),
        ('Huawei',   'China',          'Serie Pura, Mate y ecosistemas HarmonyOS orientados a camara y diseno.'),
        ('OnePlus',  'China',          'Dispositivos de alto rendimiento serie Number y Nord con carga ultrarrapida.'),
        ('OPPO',     'China',          'Serie Find X, plegables y familia Reno enfocada en retrato y diseno delgado.'),
        ('Realme',   'China',          'Serie GT y gama media-alta centrada en rendimiento y carga rapida.'),
        ('Vivo',     'China',          'Serie X con optica ZEISS, serie V y modelos accesibles serie Y.'),
        ('Nothing',  'Reino Unido',    'Dispositivos con diseno transparente, interfaz Glyph y estetica minimalista.'),
        ('Asus',     'Taiwan',         'Telefonos gaming ROG Phone y equipos compactos Zenfone de alto rendimiento.'),
        ('Sony',     'Japon',          'Serie Xperia orientada a creacion multimedia, fotografia y video profesional.'),
        ('Infinix',  'China',          'Serie GT, Note y Hot con opciones gaming y gran capacidad a precio accesible.')
    ) AS v(Nombre, PaisOrigen, Descripcion)
)
MERGE Marcas AS target
USING MarcasDesc AS source
    ON LOWER(LTRIM(RTRIM(target.Nombre))) = LOWER(LTRIM(RTRIM(source.Nombre))) AND target.Activo = 1
WHEN MATCHED THEN
    UPDATE SET target.Descripcion = source.Descripcion
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Nombre, PaisOrigen, Descripcion, Activo)
    VALUES (source.Nombre, source.PaisOrigen, source.Descripcion, 1);
GO