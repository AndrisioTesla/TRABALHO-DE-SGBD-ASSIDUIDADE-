-- Criar a base de dados VendasDB
CREATE DATABASE VendasDB;
GO

USE VendasDB;
GO

-- Tabela de Produtos
CREATE TABLE Produtos (
    ProdutoID INT IDENTITY(101,1) PRIMARY KEY,
    NomeProduto NVARCHAR(100) NOT NULL,
    Descricao NVARCHAR(255) NULL,
    Preco DECIMAL(10,2) NOT NULL,
    Stock INT NOT NULL CHECK (Stock >= 0)
);
GO

-- Tabela de Log de Transferências (para histórico e relatório)
CREATE TABLE TransferLog (
    LogID INT IDENTITY(1,1) PRIMARY KEY,
    ProdutoOrigemID INT NOT NULL,
    ProdutoDestinoID INT NOT NULL,
    Quantidade INT NOT NULL,
    DataHora DATETIME NOT NULL DEFAULT GETDATE(),
    Utilizador NVARCHAR(100) NOT NULL,
    Estado NVARCHAR(50) NOT NULL, -- 'Sucesso' ou 'Falha (Stock insuficiente)'
    FOREIGN KEY (ProdutoOrigemID) REFERENCES Produtos(ProdutoID),
    FOREIGN KEY (ProdutoDestinoID) REFERENCES Produtos(ProdutoID)
);
GO

-- Inserir produtos de exemplo
SET IDENTITY_INSERT Produtos ON;
INSERT INTO Produtos (ProdutoID, NomeProduto, Descricao, Preco, Stock) VALUES
(101, 'Produto A', 'Descrição do Produto A', 10.00, 100),
(102, 'Produto B', 'Descrição do Produto B', 12.00, 50),
(103, 'Produto C', 'Descrição do Produto C', 15.00, 200);
SET IDENTITY_INSERT Produtos OFF;
GO