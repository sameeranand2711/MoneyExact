namespace MoneyExact;

public static class IsoCurrencies
{
    public const string SourceIdentity = "SIX Group ISO 4217 currency-list data";
    public const string SourceUrl = "https://www.six-group.com/en/products-services/financial-information/data-services/data-center.html";
    public const string DatasetVersion = "2026-12-01-snapshot";
    public const string DatasetHash = "bundled-transformed-currency-definitions";

    public static IReadOnlyList<CurrencyDefinition> All { get; } = CreateAll();

    private static IReadOnlyList<CurrencyDefinition> CreateAll()
    {
        var values = new[]
        {
            ("AED","784","UAE Dirham","Dirham",2),("AFN","971","Afghani","Afghan",2),
            ("ALL","008","Lek","Lek",2),("AMD","051","Armenian Dram","Dram",2),
            ("ANG","532","Netherlands Antillean Guilder","Guilder",2),("AOA","973","Kwanza","Kwanza",2),
            ("ARS","032","Argentine Peso","Peso",2),("AUD","036","Australian Dollar","Dollar",2),
            ("AWG","533","Aruban Florin","Florin",2),("AZN","944","Azerbaijan Manat","Manat",2),
            ("BAM","977","Convertible Mark","Mark",2),("BBD","052","Barbados Dollar","Dollar",2),
            ("BDT","050","Taka","Taka",2),("BGN","975","Bulgarian Lev","Lev",2),
            ("BHD","048","Bahraini Dinar","Dinar",3),("BIF","108","Burundi Franc","Franc",0),
            ("BMD","060","Bermudian Dollar","Dollar",2),("BND","096","Brunei Dollar","Dollar",2),
            ("BOB","068","Boliviano","Boliviano",2),("BOV","984","Mvdol","Mvdol",2),
            ("BRL","986","Brazilian Real","Real",2),("BSD","044","Bahamian Dollar","Dollar",2),
            ("BTN","064","Ngultrum","Ngultrum",2),("BWP","072","Pula","Pula",2),
            ("BYN","933","Belarusian Ruble","Ruble",2),("BZD","084","Belize Dollar","Dollar",2),
            ("CAD","124","Canadian Dollar","Dollar",2),("CDF","976","Congolese Franc","Franc",2),
            ("CHE","947","WIR Euro","WIR Euro",2),("CHF","756","Swiss Franc","Franc",2),
            ("CHW","948","WIR Franc","WIR Franc",2),("CLF","990","Unidad de Fomento","UF",4),
            ("CLP","152","Chilean Peso","Peso",0),("CNY","156","Yuan Renminbi","Yuan",2),
            ("COP","170","Colombian Peso","Peso",2),("COU","970","Unidad de Valor Real","UVR",2),
            ("CRC","188","Costa Rican Colon","Colon",2),("CUP","192","Cuban Peso","Peso",2),
            ("CVE","132","Cabo Verde Escudo","Escudo",2),("CZK","203","Czech Koruna","Koruna",2),
            ("DJF","262","Djibouti Franc","Franc",0),("DKK","208","Danish Krone","Krone",2),
            ("DOP","214","Dominican Peso","Peso",2),("DZD","012","Algerian Dinar","Dinar",2),
            ("EGP","818","Egyptian Pound","Pound",2),("ERN","232","Nakfa","Nakfa",2),
            ("ETB","230","Ethiopian Birr","Birr",2),("EUR","978","Euro","Euro",2),
            ("FJD","242","Fiji Dollar","Dollar",2),("FKP","238","Falkland Islands Pound","Pound",2),
            ("GBP","826","Pound Sterling","Pound",2),("GEL","981","Lari","Lari",2),
            ("GHS","936","Ghana Cedi","Cedi",2),("GIP","292","Gibraltar Pound","Pound",2),
            ("GMD","270","Dalasi","Dalasi",2),("GNF","324","Guinean Franc","Franc",0),
            ("GTQ","320","Quetzal","Quetzal",2),("GYD","328","Guyana Dollar","Dollar",2),
            ("HKD","344","Hong Kong Dollar","Dollar",2),("HNL","340","Lempira","Lempira",2),
            ("HTG","332","Gourde","Gourde",2),("HUF","348","Forint","Forint",2),
            ("IDR","360","Rupiah","Rupiah",2),("ILS","376","New Israeli Sheqel","Shekel",2),
            ("INR","356","Indian Rupee","Rupee",2),("IQD","368","Iraqi Dinar","Dinar",3),
            ("IRR","364","Iranian Rial","Rial",2),("ISK","352","Iceland Krona","Krona",0),
            ("JMD","388","Jamaican Dollar","Dollar",2),("JPY","392","Yen","Yen",0),
            ("JOD","400","Jordanian Dinar","Dinar",3),("KES","404","Kenyan Shilling","Shilling",2),
            ("KGS","417","Som","Som",2),("KHR","116","Riel","Riel",2),
            ("KMF","174","Comorian Franc","Franc",0),("KPW","408","North Korean Won","Won",2),
            ("KRW","410","Won","Won",0),("KWD","414","Kuwaiti Dinar","Dinar",3),
            ("KYD","136","Cayman Islands Dollar","Dollar",2),("KZT","398","Tenge","Tenge",2),
            ("LAK","418","Lao Kip","Kip",2),("LBP","422","Lebanese Pound","Pound",2),
            ("LKR","144","Sri Lanka Rupee","Rupee",2),("LRD","430","Liberian Dollar","Dollar",2),
            ("LSL","426","Loti","Loti",2),("LYD","434","Libyan Dinar","Dinar",3),
            ("MAD","504","Moroccan Dirham","Dirham",2),("MDL","498","Moldovan Leu","Leu",2),
            ("MGA","969","Malagasy Ariary","Ariary",2),("MKD","807","Denar","Denar",2),
            ("MMK","104","Kyat","Kyat",2),("MNT","496","Tugrik","Tugrik",2),
            ("MOP","446","Pataca","Pataca",2),("MRU","929","Ouguiya","Ouguiya",2),
            ("MUR","480","Mauritius Rupee","Rupee",2),("MVR","462","Rufiyaa","Rufiyaa",2),
            ("MWK","454","Malawi Kwacha","Kwacha",2),("MXN","484","Mexican Peso","Peso",2),
            ("MXV","979","Mexican Unidad de Inversion","UDI",2),("MYR","458","Malaysian Ringgit","Ringgit",2),
            ("MZN","943","Mozambique Metical","Metical",2),("NAD","516","Namibia Dollar","Dollar",2),
            ("NGN","566","Naira","Naira",2),("NIO","558","Cordoba Oro","Cordoba",2),
            ("NOK","578","Norwegian Krone","Krone",2),("NPR","524","Nepalese Rupee","Rupee",2),
            ("NZD","554","New Zealand Dollar","Dollar",2),("OMR","512","Rial Omani","Rial",3),
            ("PAB","590","Balboa","Balboa",2),("PEN","604","Sol","Sol",2),
            ("PGK","598","Kina","Kina",2),("PHP","608","Philippine Peso","Peso",2),
            ("PKR","586","Pakistan Rupee","Rupee",2),("PLN","985","Polish Zloty","Zloty",2),
            ("PYG","600","Guarani","Guarani",0),("QAR","634","Qatari Rial","Rial",2),
            ("RON","946","Romanian Leu","Leu",2),("RSD","941","Serbian Dinar","Dinar",2),
            ("RUB","643","Russian Ruble","Ruble",2),("RWF","646","Rwanda Franc","Franc",0),
            ("SAR","682","Saudi Riyal","Rial",2),("SBD","090","Solomon Islands Dollar","Dollar",2),
            ("SCR","690","Seychelles Rupee","Rupee",2),("SDG","938","Sudanese Pound","Pound",2),
            ("SEK","752","Swedish Krona","Krona",2),("SGD","702","Singapore Dollar","Dollar",2),
            ("SHP","654","Saint Helena Pound","Pound",2),("SLE","925","Leone","Leone",2),
            ("SLL","694","Leone","Leone",2),("SOS","706","Somali Shilling","Shilling",2),
            ("SRD","968","Suriname Dollar","Dollar",2),("SSP","728","South Sudanese Pound","Pound",2),
            ("STN","930","Dobra","Dobra",2),("SVC","222","Salvadoran Colon","Colon",2),
            ("SYP","760","Syrian Pound","Pound",2),("SZL","748","Lilangeni","Lilangeni",2),
            ("THB","764","Baht","Baht",2),("TJS","972","Somoni","Somoni",2),
            ("TMT","934","Turkmenistan Manat","Manat",2),("TND","788","Tunisian Dinar","Dinar",3),
            ("TOP","776","Pa'anga","Paanga",2),("TRY","949","Turkish Lira","Lira",2),
            ("TTD","780","Trinidad and Tobago Dollar","Dollar",2),("TWD","901","New Taiwan Dollar","Dollar",2),
            ("TZS","834","Tanzanian Shilling","Shilling",2),("UAH","980","Hryvnia","Hryvnia",2),
            ("UGX","800","Uganda Shilling","Shilling",0),("USD","840","US Dollar","Dollar",2),
            ("USN","997","US Dollar (Next day)","Dollar",2),("UYI","940","Uruguay Peso en Unidades Indexadas","UI",0),
            ("UYU","858","Peso Uruguayo","Peso",2),("UYW","927","Unidad Previsional","UP",4),
            ("UZS","860","Uzbekistan Sum","Sum",2),("VED","926","Bolivar Soberano","Bolivar",2),
            ("VES","928","Bolivar Soberano","Bolivar",2),("VND","704","Dong","Dong",0),
            ("VUV","548","Vatu","Vatu",0),("WST","882","Tala","Tala",2),
            ("XAF","950","CFA Franc BEAC","Franc",0),("XAG","961","Silver","Silver",0),
            ("XAU","959","Gold","Gold",0),("XBA","955","Bond Markets Unit European Composite Unit","EMU",0),
            ("XBB","956","Bond Markets Unit European Monetary Unit","EMU",0),("XBC","957","Bond Markets Unit European Unit of Account 9","EUA",0),
            ("XBD","958","Bond Markets Unit European Unit of Account 17","EUA",0),("XCD","951","East Caribbean Dollar","Dollar",2),
            ("XDR","960","SDR","SDR",0),("XOF","952","CFA Franc BCEAO","Franc",0),
            ("XPD","964","Palladium","Palladium",0),("XPF","953","CFP Franc","Franc",0),
            ("XPT","962","Platinum","Platinum",0),("XSU","994","SUCRE","SUCRE",0),
            ("XTS","963","Codes specifically reserved for testing","Testing",0),("XUA","965","ADB Unit of Account","ADB",0),
            ("XXX","999","The codes assigned for transactions where no currency is involved","None",0),
            ("YER","886","Yemeni Rial","Rial",2),("ZAR","710","Rand","Rand",2),
            ("ZMW","894","Zambian Kwacha","Kwacha",2),("ZWL","932","Zimbabwe Dollar","Dollar",2)
        };
        return values.Select(v => new CurrencyDefinition(
            CurrencyId.Parse("ISO:" + v.Item1), v.Item1, v.Item3, v.Item5, 1, v.Item4, v.Item2)).ToArray();
    }

    public static CurrencyDefinition Usd => All.Single(v => v.Code == "USD");
    public static CurrencyDefinition Inr => All.Single(v => v.Code == "INR");
    public static CurrencyDefinition Jpy => All.Single(v => v.Code == "JPY");
    public static CurrencyDefinition Kwd => All.Single(v => v.Code == "KWD");
}
