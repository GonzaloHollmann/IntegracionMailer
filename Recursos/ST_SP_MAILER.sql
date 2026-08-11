ALTER PROCEDURE ST_SP_MAILER()
LANGUAGE SQLSCRIPT
AS
BEGIN
    DECLARE id_val INTEGER;
    SELECT COALESCE(MAX("ID"), 0) INTO id_val FROM ST_TBL_MAILER;

    INSERT INTO ST_TBL_MAILER (
        "ID", "InsertDate", "InsertTime", "DocEntry", "ObjType", "DocNum", 
        "CardCode", "CardName", "MailTo", "Asunto", "Cuerpo", "FileName", "Enviado", "EnvioNro"
    )
    SELECT 
        id_val + ROW_NUMBER() OVER(ORDER BY T0."DocEntry") AS "ID",
        CURRENT_DATE AS "InsertDate",
        CURRENT_TIME AS "InsertTime",
        T0."DocEntry",
        T0."ObjType",
        T0."DocNum",
        T0."CardCode",
        T0."CardName",
        -- Mail: Prioriza contacto grupo Facturacion, sino mail de la ficha del cliente
        COALESCE(T_CONT."E_MailL", T1."E_Mail") AS "MailTo",
        -- Asunto y Cuerpo (Parametrización SGCP)
        CAST(T_ADP."EmailSbj" AS NVARCHAR(254)) AS "Asunto",
        T_ADP."EmailBody" AS "Cuerpo",
        -- NOMBRE DEL PDF: Resumen y Factura_[Nombre]_[POI]-[Numero]_[Fecha].pdf
		'Resumen y Factura_' || REPLACE(REPLACE(T0."CardName", '.', ''), ' ', '_') || '_' || IFNULL(T0."PTICode", '0000') || '-' || LPAD(CAST(COALESCE(T0."FolioNum", T0."FolNumFrom", T0."DocNum") AS NVARCHAR), 8, '0') || '_' || TO_CHAR(T0."DocDate", 'YYYYMMDD') || '.pdf' AS "FileName",
		'N' AS "Enviado",
        -- Calculamos qué número de envío corresponde para este documento
        (SELECT COUNT(*) FROM ST_TBL_MAILER X WHERE X."DocEntry" = T0."DocEntry" AND X."ObjType" = T0."ObjType") + 1 AS "EnvioNro"
    FROM OINV T0
    INNER JOIN OCRD T1 ON T0."CardCode" = T1."CardCode"
    -- Filtro de Contacto por Grupo de correo electrónico 'Facturacion' (directo en OCPR)
    LEFT JOIN (
        SELECT "CardCode", MAX("E_MailL") AS "E_MailL" 
        FROM OCPR 
        WHERE "EmlGrpCode" = 'Facturacion'
        GROUP BY "CardCode"
    ) T_CONT ON T0."CardCode" = T_CONT."CardCode"
    -- Join para obtener la parametrización de ADP1
    LEFT JOIN (
        SELECT "PrintId", "ObjType", "EmailSbj", "EmailBody"
        FROM ADP1
        WHERE "PrintId" = 'SGCP'
    ) T_ADP ON T0."ObjType" = T_ADP."ObjType"
    WHERE 
      T0."DocDate" >= '2024-06-30'  --ver bien como tomar hasta donde es la migracion inicial.
      AND T0."Series" IN (4, 5, 105, 111) 
      AND T0."PTICode" IN ('00001', '00002')
      AND T1."QryGroup7" = 'Y' -- FILTRO CLAVE: Propiedad 7 "Enviar por mail" debe ser SI
      -- EVALUACIÓN DEL UDF DE SAP:
      AND COALESCE(T0."U_Enviado", 'N') = 'N'
      -- EVITAR DUPLICADOS SI YA HAY UN PROCESO PENDIENTE EN LA TABLA INTERMEDIA:
      AND NOT EXISTS (
          SELECT 1 FROM ST_TBL_MAILER T3 
          WHERE T3."DocEntry" = T0."DocEntry" 
            AND T3."ObjType" = T0."ObjType" 
            AND T3."Enviado" = 'N'
      );
END;