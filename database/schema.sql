-- ============================================================================
-- ToursPlatform — Esquema completo de Base de Datos (SQL Server 2022)
-- Ejecutar en SQL Server Management Studio (SSMS), Azure Data Studio o sqlcmd.
-- Nota: ToursPlatform.API también crea automáticamente estas tablas al arrancar.
-- ============================================================================

IF DB_ID(N'ToursPlatformDb') IS NULL
BEGIN
    CREATE DATABASE [ToursPlatformDb];
END
GO

USE [ToursPlatformDb];
GO

-- 1. Seguridad ASP.NET Core Identity (Usuarios y Roles RBAC)
IF OBJECT_ID(N'[dbo].[AspNetRoles]', N'U') IS NULL
CREATE TABLE [dbo].[AspNetRoles] (
    [Id] nvarchar(450) NOT NULL PRIMARY KEY,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL
);
GO

IF OBJECT_ID(N'[dbo].[AspNetUsers]', N'U') IS NULL
CREATE TABLE [dbo].[AspNetUsers] (
    [Id] nvarchar(450) NOT NULL PRIMARY KEY,
    [NombreCompleto] nvarchar(max) NOT NULL,
    [Activo] bit NOT NULL DEFAULT 1,
    [CreadoEn] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL DEFAULT 0,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL DEFAULT 0,
    [TwoFactorEnabled] bit NOT NULL DEFAULT 0,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL DEFAULT 1,
    [AccessFailedCount] int NOT NULL DEFAULT 0
);
GO

IF OBJECT_ID(N'[dbo].[AspNetRoleClaims]', N'U') IS NULL
CREATE TABLE [dbo].[AspNetRoleClaims] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [RoleId] nvarchar(450) NOT NULL FOREIGN KEY REFERENCES [dbo].[AspNetRoles]([Id]) ON DELETE CASCADE,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL
);
GO

IF OBJECT_ID(N'[dbo].[AspNetUserClaims]', N'U') IS NULL
CREATE TABLE [dbo].[AspNetUserClaims] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [UserId] nvarchar(450) NOT NULL FOREIGN KEY REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL
);
GO

IF OBJECT_ID(N'[dbo].[AspNetUserLogins]', N'U') IS NULL
CREATE TABLE [dbo].[AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL FOREIGN KEY REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE,
    PRIMARY KEY ([LoginProvider], [ProviderKey])
);
GO

IF OBJECT_ID(N'[dbo].[AspNetUserRoles]', N'U') IS NULL
CREATE TABLE [dbo].[AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL FOREIGN KEY REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE,
    [RoleId] nvarchar(450) NOT NULL FOREIGN KEY REFERENCES [dbo].[AspNetRoles]([Id]) ON DELETE CASCADE,
    PRIMARY KEY ([UserId], [RoleId])
);
GO

IF OBJECT_ID(N'[dbo].[AspNetUserTokens]', N'U') IS NULL
CREATE TABLE [dbo].[AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL FOREIGN KEY REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    PRIMARY KEY ([UserId], [LoginProvider], [Name])
);
GO

-- 2. Configuración Marca Blanca y SMTP
IF OBJECT_ID(N'[dbo].[Configuraciones]', N'U') IS NULL
CREATE TABLE [dbo].[Configuraciones] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [NombreAgencia] nvarchar(120) NOT NULL,
    [EsloganEs] nvarchar(160) NOT NULL,
    [EsloganEn] nvarchar(160) NOT NULL,
    [DescripcionSeoEs] nvarchar(260) NOT NULL,
    [DescripcionSeoEn] nvarchar(260) NOT NULL,
    [HeroBadgeEs] nvarchar(120) NOT NULL,
    [HeroBadgeEn] nvarchar(120) NOT NULL,
    [HeroTituloEs] nvarchar(180) NOT NULL,
    [HeroTituloEn] nvarchar(180) NOT NULL,
    [HeroImagenUrl] nvarchar(400) NULL,
    [HeroVideoUrl] nvarchar(400) NULL,
    [SobreNosotrosTituloEs] nvarchar(140) NOT NULL,
    [SobreNosotrosTextoEs] nvarchar(1200) NOT NULL,
    [SobreNosotrosTituloEn] nvarchar(140) NOT NULL,
    [SobreNosotrosTextoEn] nvarchar(1200) NOT NULL,
    [Correo] nvarchar(200) NOT NULL,
    [Telefono] nvarchar(25) NULL,
    [WhatsApp] nvarchar(25) NULL,
    [MensajeWhatsApp] nvarchar(300) NOT NULL,
    [Direccion] nvarchar(200) NULL,
    [InstagramUrl] nvarchar(250) NULL,
    [FacebookUrl] nvarchar(250) NULL,
    [TikTokUrl] nvarchar(250) NULL,
    [YouTubeUrl] nvarchar(250) NULL,
    [XUrl] nvarchar(250) NULL,
    [TripAdvisorUrl] nvarchar(250) NULL,
    [GoogleMapsUrl] nvarchar(400) NULL,
    [WazeUrl] nvarchar(400) NULL,
    [LogoUrl] nvarchar(300) NULL,
    [FaviconUrl] nvarchar(300) NULL,
    [ColorPrimario] nvarchar(max) NOT NULL,
    [ColorSecundario] nvarchar(max) NOT NULL,
    [ColorAcento] nvarchar(max) NOT NULL,
    [ColorFondo] nvarchar(max) NOT NULL,
    [ColorTexto] nvarchar(max) NOT NULL,
    [Moneda] nvarchar(3) NOT NULL DEFAULT N'USD',
    [GuiasDisponibles] int NOT NULL DEFAULT 3,
    [Tipografia] nvarchar(60) NOT NULL DEFAULT N'Plus Jakarta Sans',
    [AnuncioEs] nvarchar(180) NULL,
    [AnuncioEn] nvarchar(180) NULL,
    [SmtpActivo] bit NOT NULL DEFAULT 0,
    [SmtpHost] nvarchar(160) NULL,
    [SmtpPuerto] int NOT NULL DEFAULT 587,
    [SmtpUsuario] nvarchar(200) NULL,
    [SmtpPassword] nvarchar(300) NULL,
    [SmtpUsarSsl] bit NOT NULL DEFAULT 1,
    [SmtpRemitenteNombre] nvarchar(120) NULL,
    [ActualizadoEn] datetime2 NOT NULL DEFAULT GETUTCDATE()
);
GO

-- 3. Tours, Galería, Paradas y Preguntas Frecuentes
IF OBJECT_ID(N'[dbo].[Tours]', N'U') IS NULL
CREATE TABLE [dbo].[Tours] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [TituloEs] nvarchar(150) NOT NULL,
    [TituloEn] nvarchar(150) NULL,
    [Slug] nvarchar(160) NOT NULL UNIQUE,
    [Zona] nvarchar(100) NOT NULL,
    [Categoria] nvarchar(100) NOT NULL,
    [Etiquetas] nvarchar(300) NULL,
    [ResumenEs] nvarchar(300) NULL,
    [ResumenEn] nvarchar(300) NULL,
    [DescripcionEs] nvarchar(max) NULL,
    [DescripcionEn] nvarchar(max) NULL,
    [DuracionMinutos] int NOT NULL DEFAULT 240,
    [PrecioAdulto] decimal(12,2) NOT NULL,
    [PrecioNino] decimal(12,2) NULL,
    [Moneda] nvarchar(3) NOT NULL DEFAULT N'USD',
    [Capacidad] int NOT NULL DEFAULT 16,
    [HorariosSalida] nvarchar(300) NULL,
    [HoraApertura] nvarchar(5) NOT NULL DEFAULT N'07:00',
    [HoraCierre] nvarchar(5) NOT NULL DEFAULT N'17:00',
    [GuiasRequeridos] int NOT NULL DEFAULT 1,
    [ItinerarioEs] nvarchar(max) NULL,
    [QueLlevarEs] nvarchar(max) NULL,
    [EstadoCaminos] nvarchar(400) NULL,
    [MejoresHorasSalida] nvarchar(200) NULL,
    [InfoPeajes] nvarchar(200) NULL,
    [Recomienda4x4] bit NOT NULL DEFAULT 0,
    [Latitud] decimal(9,6) NULL,
    [Longitud] decimal(9,6) NULL,
    [ImagenPrincipalUrl] nvarchar(300) NULL,
    [YoutubeVideoId] nvarchar(400) NULL,
    [Destacado] bit NOT NULL DEFAULT 0,
    [Activo] bit NOT NULL DEFAULT 1,
    [ActualizadoEn] datetime2 NOT NULL DEFAULT GETUTCDATE()
);
GO

IF OBJECT_ID(N'[dbo].[Paradas]', N'U') IS NULL
CREATE TABLE [dbo].[Paradas] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [TourId] int NOT NULL FOREIGN KEY REFERENCES [dbo].[Tours]([Id]) ON DELETE CASCADE,
    [Nombre] nvarchar(120) NOT NULL,
    [Tipo] nvarchar(40) NOT NULL,
    [Descripcion] nvarchar(500) NULL,
    [Latitud] decimal(9,6) NOT NULL,
    [Longitud] decimal(9,6) NOT NULL,
    [Orden] int NOT NULL DEFAULT 0
);
GO

IF OBJECT_ID(N'[dbo].[TourFotos]', N'U') IS NULL
CREATE TABLE [dbo].[TourFotos] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [TourId] int NOT NULL FOREIGN KEY REFERENCES [dbo].[Tours]([Id]) ON DELETE CASCADE,
    [Url] nvarchar(300) NOT NULL,
    [TextoAlt] nvarchar(150) NOT NULL,
    [Orden] int NOT NULL DEFAULT 0
);
GO

IF OBJECT_ID(N'[dbo].[TourFaqs]', N'U') IS NULL
CREATE TABLE [dbo].[TourFaqs] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [TourId] int NOT NULL FOREIGN KEY REFERENCES [dbo].[Tours]([Id]) ON DELETE CASCADE,
    [Pregunta] nvarchar(250) NOT NULL,
    [Respuesta] nvarchar(2000) NOT NULL
);
GO

-- 4. Reservas, Pagos y Recordatorios
IF OBJECT_ID(N'[dbo].[Reservas]', N'U') IS NULL
CREATE TABLE [dbo].[Reservas] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [CodigoReserva] nvarchar(12) NOT NULL UNIQUE,
    [TourId] int NOT NULL FOREIGN KEY REFERENCES [dbo].[Tours]([Id]),
    [FechaTour] date NOT NULL,
    [HoraSalida] nvarchar(10) NOT NULL,
    [Adultos] int NOT NULL,
    [Ninos] int NOT NULL DEFAULT 0,
    [Total] decimal(12,2) NOT NULL,
    [Moneda] nvarchar(3) NOT NULL DEFAULT N'USD',
    [NombreCliente] nvarchar(120) NOT NULL,
    [Correo] nvarchar(200) NOT NULL,
    [Telefono] nvarchar(25) NOT NULL,
    [Comentarios] nvarchar(500) NULL,
    [Estado] int NOT NULL DEFAULT 0,         -- 0=Pendiente, 1=Confirmada, 2=Cancelada
    [FechaReserva] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    [EstadoPago] int NOT NULL DEFAULT 0,     -- 0=Pendiente, 1=Pagado, 2=Reembolsado
    [MetodoPago] nvarchar(40) NULL,
    [ReferenciaPago] nvarchar(80) NULL,
    [NumeroFactura] nvarchar(30) NULL,
    [FechaPago] datetime2 NULL,
    [RecordatorioEnviadoEn] datetime2 NULL
);
GO

-- 5. Blog SEO Bilingüe (ES / EN)
IF OBJECT_ID(N'[dbo].[Articulos]', N'U') IS NULL
CREATE TABLE [dbo].[Articulos] (
    [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Titulo] nvarchar(160) NOT NULL,
    [TituloEn] nvarchar(160) NULL,
    [Slug] nvarchar(160) NOT NULL UNIQUE,
    [Extracto] nvarchar(300) NULL,
    [ExtractoEn] nvarchar(300) NULL,
    [Contenido] nvarchar(max) NOT NULL,
    [ContenidoEn] nvarchar(max) NULL,
    [Autor] nvarchar(100) NOT NULL DEFAULT N'Equipo Editorial',
    [ZonaRelacionada] nvarchar(100) NULL,
    [Publicado] bit NOT NULL DEFAULT 1,
    [FechaPublicacion] datetime2 NOT NULL DEFAULT GETUTCDATE()
);
GO
