

数据库版本检测SQL
SELECT VERSION from PRODUCT_COMPONENT_VERSION WHERE ROWNUM = 1

//SQL Server
"SELECT compatibility_level FROM sys.databases WHERE name = db_name()";