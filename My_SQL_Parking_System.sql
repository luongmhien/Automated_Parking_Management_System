-- Tạo cơ sở dữ liệu
CREATE DATABASE quan_ly_bai_xe;
USE quan_ly_bai_xe;

CREATE TABLE Users (
    user_id INT AUTO_INCREMENT PRIMARY KEY,
    full_name VARCHAR(100),
    phone VARCHAR(20),
    email VARCHAR(100),	
    username VARCHAR(50),
    password VARCHAR(100),
    role ENUM('Admin', 'Staff', 'Customer'),
    created_at DATETIME
);

CREATE TABLE Login_History (
    login_id INT AUTO_INCREMENT PRIMARY KEY,
    user_id INT,
    login_time DATETIME,
    logout_time DATETIME,
    ip_address VARCHAR(45),
    FOREIGN KEY (user_id) REFERENCES Users(user_id)
);

CREATE TABLE Monthly_Tickets (
	owner_id INT AUTO_INCREMENT PRIMARY KEY,
    license_plate_m VARCHAR(20) NOT NULL,
    owner_name VARCHAR(100) NOT NULL,
	entry_time DATETIME,
    exit_time DATETIME,
    activation_date DATE NOT NULL,
    expiration_date DATE NOT NULL,
    status ENUM('In', 'Out') DEFAULT 'Out',
    UNIQUE (license_plate_m)
);

CREATE TABLE Daily_Tickets (
	owner_id INT AUTO_INCREMENT PRIMARY KEY,
    license_plate_d VARCHAR(20) NOT NULL,
    entry_time DATETIME NOT NULL,
    exit_time DATETIME,
    fee DECIMAL(10,2) DEFAULT 0.00,
    status ENUM('In', 'Out') DEFAULT 'In',
    UNIQUE (license_plate_d)
);

CREATE TABLE Vehicle_Records (
    record_id INT AUTO_INCREMENT PRIMARY KEY,
    license_plate VARCHAR(20) NOT NULL,
    entry_date DATE NOT NULL,
    entry_time TIME NOT NULL,
    exit_date DATE,
    exit_time TIME,
    entry_plate_image VARCHAR(255) NOT NULL,
    exit_plate_image VARCHAR(255),
    ticket_type ENUM('Monthly', 'Daily') NOT NULL,
    INDEX idx_license_plate (license_plate)
);

CREATE TABLE Daily_Tickets_History (
    history_id INT AUTO_INCREMENT PRIMARY KEY,
    owner_id INT NOT NULL,
    license_plate_d VARCHAR(20) NOT NULL,
    entry_time DATETIME NOT NULL,
    exit_time DATETIME,
    fee DECIMAL(10,2) DEFAULT 0.00,
    status ENUM('In', 'Out') DEFAULT 'In',
    recorded_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE Monthly_Tickets_History (
    history_id INT AUTO_INCREMENT PRIMARY KEY,
    owner_id INT NOT NULL,
    license_plate_m VARCHAR(20) NOT NULL,
    owner_name VARCHAR(100) NOT NULL,
    entry_time DATETIME NOT NULL,
    exit_time DATETIME,
    activation_date DATE NOT NULL,
    expiration_date DATE NOT NULL,
    status ENUM('In', 'Out') DEFAULT 'Out',
    recorded_at DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE User_Accounts (
    user_id INT AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE,
    email VARCHAR(100) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    full_name VARCHAR(100) NOT NULL,
    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    last_login_at DATETIME,
    login_count INT DEFAULT 0,
    is_active BOOLEAN DEFAULT TRUE,
    INDEX idx_username (username),
    INDEX idx_email (email)
);
