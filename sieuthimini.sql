CREATE DATABASE  IF NOT EXISTS `sieuthimini` /*!40100 DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci */ /*!80016 DEFAULT ENCRYPTION='N' */;
USE `sieuthimini`;
-- MySQL dump 10.13  Distrib 8.0.45, for Win64 (x86_64)
--
-- Host: 127.0.0.1    Database: sieuthimini
-- ------------------------------------------------------
-- Server version	8.0.45

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `bill`
--

DROP TABLE IF EXISTS `bill`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `bill` (
  `BillID` int NOT NULL AUTO_INCREMENT,
  `CustomerID` varchar(50) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `EmployeeID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `PromotionID` varchar(50) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `SubTotal` decimal(15,2) DEFAULT '0.00',
  `DiscountAmount` decimal(15,2) DEFAULT '0.00',
  `AppliedPoints` int DEFAULT '0',
  `FinalAmount` decimal(15,2) DEFAULT '0.00',
  `Status` enum('Pending','Paid','Cancelled') COLLATE utf8mb4_unicode_ci DEFAULT 'Pending',
  `IsPaid` tinyint(1) DEFAULT '0',
  `CreatedAt` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`BillID`),
  KEY `FK_Bill_Customer` (`CustomerID`),
  KEY `FK_Bill_Employee` (`EmployeeID`),
  KEY `FK_Bill_Promotion` (`PromotionID`),
  CONSTRAINT `FK_Bill_Customer` FOREIGN KEY (`CustomerID`) REFERENCES `customer` (`CustomerID`),
  CONSTRAINT `FK_Bill_Employee` FOREIGN KEY (`EmployeeID`) REFERENCES `employee` (`EmployeeID`),
  CONSTRAINT `FK_Bill_Promotion` FOREIGN KEY (`PromotionID`) REFERENCES `promotion` (`PromotionID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `bill`
--

LOCK TABLES `bill` WRITE;
/*!40000 ALTER TABLE `bill` DISABLE KEYS */;
/*!40000 ALTER TABLE `bill` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `billitem`
--

DROP TABLE IF EXISTS `billitem`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `billitem` (
  `BillItemID` int NOT NULL AUTO_INCREMENT,
  `BillID` int NOT NULL,
  `ProductID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `ProductName` varchar(150) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `Quantity` int NOT NULL,
  `UnitPrice` decimal(15,2) NOT NULL,
  PRIMARY KEY (`BillItemID`),
  KEY `FK_BillItem_Bill` (`BillID`),
  KEY `FK_BillItem_Product` (`ProductID`),
  CONSTRAINT `FK_BillItem_Bill` FOREIGN KEY (`BillID`) REFERENCES `bill` (`BillID`),
  CONSTRAINT `FK_BillItem_Product` FOREIGN KEY (`ProductID`) REFERENCES `product` (`ProductID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `billitem`
--

LOCK TABLES `billitem` WRITE;
/*!40000 ALTER TABLE `billitem` DISABLE KEYS */;
/*!40000 ALTER TABLE `billitem` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `category`
--

DROP TABLE IF EXISTS `category`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `category` (
  `CategoryID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Name` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Description` text COLLATE utf8mb4_unicode_ci,
  `IsActive` tinyint(1) DEFAULT '1',
  PRIMARY KEY (`CategoryID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `category`
--

LOCK TABLES `category` WRITE;
/*!40000 ALTER TABLE `category` DISABLE KEYS */;
INSERT INTO `category` VALUES ('DM01','Đồ uống','Nước khoáng, nước ngọt, sữa các loại',1),('DM02','Thực phẩm khô','Mì ăn liền, dầu ăn, gia vị cơ bản',1),('DM03','Bánh kẹo','Bánh quy, snack, đồ ăn vặt',1);
/*!40000 ALTER TABLE `category` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `customer`
--

DROP TABLE IF EXISTS `customer`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `customer` (
  `CustomerID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `ShoppingPoints` int DEFAULT '0',
  `TotalSpent` decimal(15,2) DEFAULT '0.00',
  `Tier` enum('Standard','Silver','Gold','VIP') COLLATE utf8mb4_unicode_ci DEFAULT 'Standard',
  PRIMARY KEY (`CustomerID`),
  CONSTRAINT `FK_Customer_Person` FOREIGN KEY (`CustomerID`) REFERENCES `person` (`PersonID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `customer`
--

LOCK TABLES `customer` WRITE;
/*!40000 ALTER TABLE `customer` DISABLE KEYS */;
INSERT INTO `customer` VALUES ('KH01',0,0.00,'Standard'),('KH02',0,0.00,'Standard');
/*!40000 ALTER TABLE `customer` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `employee`
--

DROP TABLE IF EXISTS `employee`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `employee` (
  `EmployeeID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Birthday` datetime DEFAULT NULL,
  `Gender` enum('Male','Female','Other') COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `Identification` varchar(30) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `Role` enum('Manager','Cashier','WarehouseStaff') COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `BaseSalary` decimal(15,2) DEFAULT '0.00',
  `IsWorking` tinyint(1) DEFAULT '1',
  PRIMARY KEY (`EmployeeID`),
  CONSTRAINT `FK_Employee_Person` FOREIGN KEY (`EmployeeID`) REFERENCES `person` (`PersonID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `employee`
--

LOCK TABLES `employee` WRITE;
/*!40000 ALTER TABLE `employee` DISABLE KEYS */;
INSERT INTO `employee` VALUES ('NV01','1995-05-15 00:00:00','Male','001095000001','Manager',15000000.00,1),('NV02','2002-08-20 00:00:00','Female','001202000002','Cashier',8000000.00,1),('NV03','2000-03-10 00:00:00','Male','001200000003','WarehouseStaff',9000000.00,1);
/*!40000 ALTER TABLE `employee` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `payment`
--

DROP TABLE IF EXISTS `payment`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `payment` (
  `PaymentID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `BillID` int NOT NULL,
  `AmountPaid` decimal(15,2) NOT NULL,
  `ChangeAmount` decimal(15,2) DEFAULT '0.00',
  `PaymentMethod` enum('Cash','QRTransfer','Card') COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `PaymentDate` datetime DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`PaymentID`),
  KEY `FK_Payment_Bill` (`BillID`),
  CONSTRAINT `FK_Payment_Bill` FOREIGN KEY (`BillID`) REFERENCES `bill` (`BillID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `payment`
--

LOCK TABLES `payment` WRITE;
/*!40000 ALTER TABLE `payment` DISABLE KEYS */;
/*!40000 ALTER TABLE `payment` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `person`
--

DROP TABLE IF EXISTS `person`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `person` (
  `PersonID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `FullName` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `PhoneNumber` varchar(20) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `Address` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  PRIMARY KEY (`PersonID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `person`
--

LOCK TABLES `person` WRITE;
/*!40000 ALTER TABLE `person` DISABLE KEYS */;
INSERT INTO `person` VALUES ('KH01','Phạm Minh Anh','0987654321','Hà Nội'),('KH02','Hoàng Gia Huy','0976543210','Hà Nội'),('NV01','Nguyễn Văn Quản Lý','0901234567','Hà Nội'),('NV02','Trần Thị Thu Ngân','0912345678','Hà Nội'),('NV03','Lê Văn Thủ Kho','0923456789','Hà Nội');
/*!40000 ALTER TABLE `person` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `product`
--

DROP TABLE IF EXISTS `product`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `product` (
  `ProductID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Barcode` varchar(50) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `Name` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `ImportPrice` decimal(15,2) DEFAULT '0.00',
  `SellingPrice` decimal(15,2) DEFAULT '0.00',
  `StockQuantity` int DEFAULT '0',
  `Unit` varchar(30) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `CategoryID` varchar(50) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `SupplierID` varchar(50) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `IsActive` tinyint(1) DEFAULT '1',
  PRIMARY KEY (`ProductID`),
  UNIQUE KEY `Barcode` (`Barcode`),
  KEY `FK_Product_Category` (`CategoryID`),
  KEY `FK_Product_Supplier` (`SupplierID`),
  CONSTRAINT `FK_Product_Category` FOREIGN KEY (`CategoryID`) REFERENCES `category` (`CategoryID`),
  CONSTRAINT `FK_Product_Supplier` FOREIGN KEY (`SupplierID`) REFERENCES `supplier` (`SupplierID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `product`
--

LOCK TABLES `product` WRITE;
/*!40000 ALTER TABLE `product` DISABLE KEYS */;
INSERT INTO `product` VALUES ('SP01','8930000000001','Nước khoáng Lavie 500ml',3500.00,5000.00,100,'Chai','DM01','NCC01',1),('SP02','8930000000002','Coca-Cola lon 330ml',7500.00,10000.00,50,'Lon','DM01','NCC01',1),('SP03','8930000000003','Mì Hảo Hảo tôm chua cay',3200.00,4500.00,80,'Gói','DM02','NCC02',1),('SP04','8930000000004','Dầu ăn Neptune 1L',48000.00,62000.00,30,'Chai','DM02','NCC02',1),('SP05','8930000000005','Sữa tươi Vinamilk 1L',28000.00,36000.00,15,'Hộp','DM01','NCC01',1),('SP06','8930000000006','Bánh quy bơ hộp thiếc (ngừng bán)',80000.00,110000.00,10,'Hộp','DM03','NCC03',0);
/*!40000 ALTER TABLE `product` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `promotion`
--

DROP TABLE IF EXISTS `promotion`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `promotion` (
  `PromotionID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Name` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `DiscountPercent` double DEFAULT '0',
  `MinOrderAmount` decimal(15,2) DEFAULT '0.00',
  `StartDate` datetime DEFAULT NULL,
  `EndDate` datetime DEFAULT NULL,
  `IsActive` tinyint(1) DEFAULT '1',
  PRIMARY KEY (`PromotionID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `promotion`
--

LOCK TABLES `promotion` WRITE;
/*!40000 ALTER TABLE `promotion` DISABLE KEYS */;
INSERT INTO `promotion` VALUES ('KM10','Giảm 10% đơn từ 100k',10,100000.00,'2026-12-01 00:00:00','2027-01-31 23:59:59',1),('KMOLD','Mã đã hết hạn (test BR04)',20,0.00,'2025-01-01 00:00:00','2025-12-31 23:59:59',1);
/*!40000 ALTER TABLE `promotion` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `stockadjustment`
--

DROP TABLE IF EXISTS `stockadjustment`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `stockadjustment` (
  `AdjustmentID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `EmployeeID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `AdjustmentDate` datetime DEFAULT CURRENT_TIMESTAMP,
  `Reason` enum('Damaged','Expired','Lost','Correction') COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `Note` text COLLATE utf8mb4_unicode_ci,
  PRIMARY KEY (`AdjustmentID`),
  KEY `FK_StockAdjustment_Employee` (`EmployeeID`),
  CONSTRAINT `FK_StockAdjustment_Employee` FOREIGN KEY (`EmployeeID`) REFERENCES `employee` (`EmployeeID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `stockadjustment`
--

LOCK TABLES `stockadjustment` WRITE;
/*!40000 ALTER TABLE `stockadjustment` DISABLE KEYS */;
/*!40000 ALTER TABLE `stockadjustment` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `stockadjustmentitem`
--

DROP TABLE IF EXISTS `stockadjustmentitem`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `stockadjustmentitem` (
  `AdjustmentItemID` int NOT NULL AUTO_INCREMENT,
  `AdjustmentID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `ProductID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `SystemQuantity` int DEFAULT '0',
  `ActualQuantity` int DEFAULT '0',
  `Difference` int DEFAULT '0',
  PRIMARY KEY (`AdjustmentItemID`),
  KEY `FK_AdjustmentItem_Adjustment` (`AdjustmentID`),
  KEY `FK_AdjustmentItem_Product` (`ProductID`),
  CONSTRAINT `FK_AdjustmentItem_Adjustment` FOREIGN KEY (`AdjustmentID`) REFERENCES `stockadjustment` (`AdjustmentID`),
  CONSTRAINT `FK_AdjustmentItem_Product` FOREIGN KEY (`ProductID`) REFERENCES `product` (`ProductID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `stockadjustmentitem`
--

LOCK TABLES `stockadjustmentitem` WRITE;
/*!40000 ALTER TABLE `stockadjustmentitem` DISABLE KEYS */;
/*!40000 ALTER TABLE `stockadjustmentitem` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `stockreceipt`
--

DROP TABLE IF EXISTS `stockreceipt`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `stockreceipt` (
  `ReceiptID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `SupplierID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `EmployeeID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `ImportDate` datetime DEFAULT CURRENT_TIMESTAMP,
  `TotalCost` decimal(15,2) DEFAULT '0.00',
  `Note` text COLLATE utf8mb4_unicode_ci,
  PRIMARY KEY (`ReceiptID`),
  KEY `FK_StockReceipt_Supplier` (`SupplierID`),
  KEY `FK_StockReceipt_Employee` (`EmployeeID`),
  CONSTRAINT `FK_StockReceipt_Employee` FOREIGN KEY (`EmployeeID`) REFERENCES `employee` (`EmployeeID`),
  CONSTRAINT `FK_StockReceipt_Supplier` FOREIGN KEY (`SupplierID`) REFERENCES `supplier` (`SupplierID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `stockreceipt`
--

LOCK TABLES `stockreceipt` WRITE;
/*!40000 ALTER TABLE `stockreceipt` DISABLE KEYS */;
/*!40000 ALTER TABLE `stockreceipt` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `stockreceiptitem`
--

DROP TABLE IF EXISTS `stockreceiptitem`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `stockreceiptitem` (
  `ReceiptItemID` int NOT NULL AUTO_INCREMENT,
  `ReceiptID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `ProductID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Quantity` int NOT NULL,
  `ImportUnitPrice` decimal(15,2) DEFAULT '0.00',
  `ExpiryDate` datetime DEFAULT NULL,
  PRIMARY KEY (`ReceiptItemID`),
  KEY `FK_ReceiptItem_Receipt` (`ReceiptID`),
  KEY `FK_ReceiptItem_Product` (`ProductID`),
  CONSTRAINT `FK_ReceiptItem_Product` FOREIGN KEY (`ProductID`) REFERENCES `product` (`ProductID`),
  CONSTRAINT `FK_ReceiptItem_Receipt` FOREIGN KEY (`ReceiptID`) REFERENCES `stockreceipt` (`ReceiptID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `stockreceiptitem`
--

LOCK TABLES `stockreceiptitem` WRITE;
/*!40000 ALTER TABLE `stockreceiptitem` DISABLE KEYS */;
/*!40000 ALTER TABLE `stockreceiptitem` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `supplier`
--

DROP TABLE IF EXISTS `supplier`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `supplier` (
  `SupplierID` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  `CompanyName` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `Hotline` varchar(20) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `ContactPerson` varchar(100) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `Address` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `IsActive` tinyint(1) DEFAULT '1',
  PRIMARY KEY (`SupplierID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `supplier`
--

LOCK TABLES `supplier` WRITE;
/*!40000 ALTER TABLE `supplier` DISABLE KEYS */;
INSERT INTO `supplier` VALUES ('NCC01','Công ty Giải khát Hà Nội','02438111222','Nguyễn Văn A','Hai Bà Trưng, Hà Nội',1),('NCC02','Công ty Thực phẩm Tân Bình','02438333444','Trần Thị B','Thanh Xuân, Hà Nội',1),('NCC03','Công ty Bánh kẹo Kinh Đô','02438555666','Lê Văn C','Cầu Giấy, Hà Nội',1);
/*!40000 ALTER TABLE `supplier` ENABLE KEYS */;
UNLOCK TABLES;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-23 22:22:18
