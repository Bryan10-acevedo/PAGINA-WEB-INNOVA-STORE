CREATE DATABASE InnovaStoreDB;
GO

USE InnovaStoreDB;
GO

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

CREATE TABLE Ventas (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    TelefonoId INT NOT NULL,
    EmpleadoId INT NOT NULL,
    Cantidad INT NOT NULL,
    PrecioUnitario DECIMAL(18,2) NOT NULL,
    Total DECIMAL(18,2) NOT NULL,
    FechaVenta DATETIME NOT NULL DEFAULT GETDATE(),
    Anulada BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Ventas_Telefonos FOREIGN KEY (TelefonoId) REFERENCES Telefonos(Id),
    CONSTRAINT FK_Ventas_Empleados FOREIGN KEY (EmpleadoId) REFERENCES Empleados(Id)
);
GO

INSERT INTO Telefonos (Marca, Modelo, Almacenamiento, Precio, Stock, ImagenUrl, Activo)
VALUES
('Apple', 'iPhone 16 Pro', '256 GB', 1199.00, 10, 'https://store.storeimages.cdn-apple.com/4982/as-images.apple.com/is/iphone-16-pro-finish-select-202409-6-3inch-naturaltitanium?wid=400&fmt=png-alpha', 1),
('Samsung', 'Galaxy S24 Ultra', '512 GB', 1299.00, 8, 'https://images.samsung.com/is/image/samsung/p6pim/latin/2401/gallery/latin-galaxy-s24-s928-sm-s928bztpgto-thumb-539573275', 1),
('Xiaomi', 'Redmi Note 13 Pro+', '256 GB', 420.00, 4, 'https://i02.appmifile.com/mi-com-product/fly-birds/redmi-note-13-pro-plus-5g/pc/img1.png', 1);
GO

INSERT INTO Empleados (NombreCompleto, Cargo, SalarioBase, Bonos, Deducciones, Activo)
VALUES
('Carlos Mendoza', 'Vendedor Senior', 450.00, 0.00, 25.00, 1),
('Andrea López', 'Asesora de Ventas', 400.00, 0.00, 20.00, 1);
GO