-- SQL SCRIPT: RefreshTokens Tablosu Oluştur

-- Database seçin (Northwind veya kendi veritabanınızı kullanın)
USE master;

-- RefreshTokens tablosu oluştur
CREATE TABLE RefreshTokens (
	Id INT PRIMARY KEY IDENTITY(1,1),
	UserId INT NOT NULL,
	Token NVARCHAR(MAX) NOT NULL,
	ExpiryDate DATETIME NOT NULL,
	IsRevoked BIT DEFAULT 0,
	CreatedDate DATETIME DEFAULT GETDATE(),
	FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
);

-- Index ekle (performans için)
CREATE INDEX IX_RefreshTokens_UserId ON RefreshTokens(UserId);
CREATE INDEX IX_RefreshTokens_Token ON RefreshTokens(Token);

-- Kontrol et
SELECT * FROM RefreshTokens;
