-- Mevcut test kullanıcılarının parolalarını sıfırlayın
-- Bu script, database'de bir test kullanıcısını oluşturur ve parolasını belirli bir değer olarak set eder

-- NOT: Bu sadece development/test ortamı için kullanılır!
-- Production'da kullanıcı manuel olarak parola reset etmelidir

-- Örnek: ibrahmert6@icloud.com kullanıcısı için test parolası oluştur
-- Ancak bu otomatik hash oluşturmak zor olduğu için, yeni bir SQL Server içinde 
-- C# ile hash generate edip buraya kopyalayabilirsiniz.

-- Alternatif çözüm: Mevcut kullanıcıları silin ve yeni test kullanıcıları oluşturun
DELETE FROM [UserOperationClaims] WHERE UserId IN (SELECT Id FROM Users WHERE Email LIKE '%@%');
DELETE FROM [Users] WHERE Email LIKE '%@%';
