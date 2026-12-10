namespace SchwiftyNET;

public sealed partial record Country
{
    /// <summary>Gets all built-in countries in alpha-2 code order; optional names may be unavailable.</summary>
    public static IReadOnlyList<Country> All { get; } = Array.AsReadOnly<Country>(
    [
        Andorra,
        UnitedArabEmirates,
        Afghanistan,
        AntiguaAndBarbuda,
        Anguilla,
        Albania,
        Armenia,
        Angola,
        Antarctica,
        Argentina,
        AmericanSamoa,
        Austria,
        Australia,
        Aruba,
        Aland,
        Azerbaijan,
        BosniaAndHerzegovina,
        Barbados,
        Bangladesh,
        Belgium,
        BurkinaFaso,
        Bulgaria,
        Bahrain,
        Burundi,
        Benin,
        SaintBarthelemy,
        Bermuda,
        Brunei,
        Bolivia,
        CaribbeanNetherlands,
        Brazil,
        Bahamas,
        Bhutan,
        BouvetIsland,
        Botswana,
        Belarus,
        Belize,
        Canada,
        CocosKeelingIslands,
        DemocraticRepublicOfTheCongo,
        CentralAfricanRepublic,
        RepublicOfTheCongo,
        Switzerland,
        IvoryCoast,
        CookIslands,
        Chile,
        Cameroon,
        China,
        Colombia,
        CostaRica,
        Cuba,
        CapeVerde,
        Curacao,
        ChristmasIsland,
        Cyprus,
        CzechRepublic,
        Germany,
        Djibouti,
        Denmark,
        Dominica,
        DominicanRepublic,
        Algeria,
        Ecuador,
        Estonia,
        Egypt,
        WesternSahara,
        Eritrea,
        Spain,
        Ethiopia,
        Finland,
        Fiji,
        FalklandIslands,
        FederatedStatesOfMicronesia,
        FaroeIslands,
        France,
        Gabon,
        UnitedKingdom,
        Grenada,
        Georgia,
        FrenchGuiana,
        Guernsey,
        Ghana,
        Gibraltar,
        Greenland,
        Gambia,
        Guinea,
        Guadeloupe,
        EquatorialGuinea,
        Greece,
        SouthGeorgiaAndTheSouthSandwichIslands,
        Guatemala,
        Guam,
        GuineaBissau,
        Guyana,
        HongKong,
        HeardIslandAndMcDonaldIslands,
        Honduras,
        Croatia,
        Haiti,
        Hungary,
        Indonesia,
        Ireland,
        Israel,
        IsleOfMan,
        India,
        BritishIndianOceanTerritory,
        Iraq,
        Iran,
        Iceland,
        Italy,
        Jersey,
        Jamaica,
        Jordan,
        Japan,
        Kenya,
        Kyrgyzstan,
        Cambodia,
        Kiribati,
        Comoros,
        SaintKittsAndNevis,
        NorthKorea,
        SouthKorea,
        Kuwait,
        CaymanIslands,
        Kazakhstan,
        Laos,
        Lebanon,
        SaintLucia,
        Liechtenstein,
        SriLanka,
        Liberia,
        Lesotho,
        Lithuania,
        Luxembourg,
        Latvia,
        Libya,
        Morocco,
        Monaco,
        Moldova,
        Montenegro,
        SaintMartin,
        Madagascar,
        MarshallIslands,
        NorthMacedonia,
        Mali,
        Myanmar,
        Mongolia,
        Macau,
        NorthernMarianaIslands,
        Martinique,
        Mauritania,
        Montserrat,
        Malta,
        Mauritius,
        Maldives,
        Malawi,
        Mexico,
        Malaysia,
        Mozambique,
        Namibia,
        NewCaledonia,
        Niger,
        NorfolkIsland,
        Nigeria,
        Nicaragua,
        Netherlands,
        Norway,
        Nepal,
        Nauru,
        Niue,
        NewZealand,
        Oman,
        Panama,
        Peru,
        FrenchPolynesia,
        PapuaNewGuinea,
        Philippines,
        Pakistan,
        Poland,
        SaintPierreAndMiquelon,
        PitcairnIslands,
        PuertoRico,
        Palestine,
        Portugal,
        Palau,
        Paraguay,
        Qatar,
        Reunion,
        Romania,
        Serbia,
        Russia,
        Rwanda,
        SaudiArabia,
        SolomonIslands,
        Seychelles,
        Sudan,
        Sweden,
        Singapore,
        SaintHelenaAscensionAndTristanDaCunha,
        Slovenia,
        SvalbardAndJanMayen,
        Slovakia,
        SierraLeone,
        SanMarino,
        Senegal,
        Somalia,
        Suriname,
        SouthSudan,
        SaoTomeAndPrincipe,
        ElSalvador,
        SintMaarten,
        Syria,
        Eswatini,
        TurksAndCaicosIslands,
        Chad,
        FrenchSouthernAndAntarcticLands,
        Togo,
        Thailand,
        Tajikistan,
        Tokelau,
        TimorLeste,
        Turkmenistan,
        Tunisia,
        Tonga,
        Turkey,
        TrinidadAndTobago,
        Tuvalu,
        Taiwan,
        Tanzania,
        Ukraine,
        Uganda,
        UnitedStatesMinorOutlyingIslands,
        UnitedStates,
        Uruguay,
        Uzbekistan,
        VaticanCity,
        SaintVincentAndTheGrenadines,
        Venezuela,
        BritishVirginIslands,
        UnitedStatesVirginIslands,
        Vietnam,
        Vanuatu,
        WallisAndFutuna,
        Samoa,
        Yemen,
        Mayotte,
        SouthAfrica,
        Zambia,
        Zimbabwe,
    ]);

    /// <summary>Creates a country record for Andorra (AD).</summary>
    public static Country Andorra => new Country("AD", "AND", "020", "Andorra");

    /// <summary>Creates a country record for United Arab Emirates (AE).</summary>
    public static Country UnitedArabEmirates => new Country("AE", "ARE", "784", "United Arab Emirates");

    /// <summary>Creates a country record for Afghanistan (AF).</summary>
    public static Country Afghanistan => new Country("AF", "AFG", "004", "Afghanistan", officialName: "Islamic Emirate of Afghanistan");

    /// <summary>Creates a country record for Antigua and Barbuda (AG).</summary>
    public static Country AntiguaAndBarbuda => new Country("AG", "ATG", "028", "Antigua and Barbuda", officialName: "Antigua and Barbuda");

    /// <summary>Creates a country record for Anguilla (AI).</summary>
    public static Country Anguilla => new Country("AI", "AIA", "660", "Anguilla", officialName: "Anguilla");

    /// <summary>Creates a country record for Albania (AL).</summary>
    public static Country Albania => new Country("AL", "ALB", "008", "Albania");

    /// <summary>Creates a country record for Armenia (AM).</summary>
    public static Country Armenia => new Country("AM", "ARM", "051", "Armenia", officialName: "Republic of Armenia");

    /// <summary>Creates a country record for Angola (AO).</summary>
    public static Country Angola => new Country("AO", "AGO", "024", "Angola");

    /// <summary>Creates a country record for Antarctica (AQ).</summary>
    public static Country Antarctica => new Country("AQ", "ATA", "010", "Antarctica");

    /// <summary>Creates a country record for Argentina (AR).</summary>
    public static Country Argentina => new Country("AR", "ARG", "032", "Argentina");

    /// <summary>Creates a country record for American Samoa (AS).</summary>
    public static Country AmericanSamoa => new Country("AS", "ASM", "016", "American Samoa", officialName: "American Samoa");

    /// <summary>Creates a country record for Austria (AT).</summary>
    public static Country Austria => new Country("AT", "AUT", "040", "Austria");

    /// <summary>Creates a country record for Australia (AU).</summary>
    public static Country Australia => new Country("AU", "AUS", "036", "Australia");

    /// <summary>Creates a country record for Aruba (AW).</summary>
    public static Country Aruba => new Country("AW", "ABW", "533", "Aruba");

    /// <summary>Creates a country record for Åland (AX).</summary>
    public static Country Aland => new Country("AX", "ALA", "248", "Åland");

    /// <summary>Creates a country record for Azerbaijan (AZ).</summary>
    public static Country Azerbaijan => new Country("AZ", "AZE", "031", "Azerbaijan");

    /// <summary>Creates a country record for Bosnia and Herzegovina (BA).</summary>
    public static Country BosniaAndHerzegovina => new Country("BA", "BIH", "070", "Bosnia and Herzegovina", officialName: "Bosnia and Herzegovina");

    /// <summary>Creates a country record for Barbados (BB).</summary>
    public static Country Barbados => new Country("BB", "BRB", "052", "Barbados", officialName: "Barbados");

    /// <summary>Creates a country record for Bangladesh (BD).</summary>
    public static Country Bangladesh => new Country("BD", "BGD", "050", "Bangladesh");

    /// <summary>Creates a country record for Belgium (BE).</summary>
    public static Country Belgium => new Country("BE", "BEL", "056", "Belgium");

    /// <summary>Creates a country record for Burkina Faso (BF).</summary>
    public static Country BurkinaFaso => new Country("BF", "BFA", "854", "Burkina Faso", officialName: "Burkina Faso");

    /// <summary>Creates a country record for Bulgaria (BG).</summary>
    public static Country Bulgaria => new Country("BG", "BGR", "100", "Bulgaria", officialName: "Republic of Bulgaria");

    /// <summary>Creates a country record for Bahrain (BH).</summary>
    public static Country Bahrain => new Country("BH", "BHR", "048", "Bahrain", officialName: "Kingdom of Bahrain");

    /// <summary>Creates a country record for Burundi (BI).</summary>
    public static Country Burundi => new Country("BI", "BDI", "108", "Burundi", officialName: "Republic of Burundi");

    /// <summary>Creates a country record for Benin (BJ).</summary>
    public static Country Benin => new Country("BJ", "BEN", "204", "Benin", officialName: "Republic of Benin");

    /// <summary>Creates a country record for Saint Barthélemy (BL).</summary>
    public static Country SaintBarthelemy => new Country("BL", "BLM", "652", "Saint Barthélemy");

    /// <summary>Creates a country record for Bermuda (BM).</summary>
    public static Country Bermuda => new Country("BM", "BMU", "060", "Bermuda", officialName: "Bermuda");

    /// <summary>Creates a country record for Brunei (BN).</summary>
    public static Country Brunei => new Country("BN", "BRN", "096", "Brunei");

    /// <summary>Creates a country record for Bolivia (BO).</summary>
    public static Country Bolivia => new Country("BO", "BOL", "068", "Bolivia", officialName: "Plurinational State of Bolivia");

    /// <summary>Creates a country record for Caribbean Netherlands (BQ).</summary>
    public static Country CaribbeanNetherlands => new Country("BQ", "BES", "535", "Caribbean Netherlands");

    /// <summary>Creates a country record for Brazil (BR).</summary>
    public static Country Brazil => new Country("BR", "BRA", "076", "Brazil");

    /// <summary>Creates a country record for Bahamas (BS).</summary>
    public static Country Bahamas => new Country("BS", "BHS", "044", "Bahamas", officialName: "Commonwealth of the Bahamas");

    /// <summary>Creates a country record for Bhutan (BT).</summary>
    public static Country Bhutan => new Country("BT", "BTN", "064", "Bhutan", officialName: "Kingdom of Bhutan");

    /// <summary>Creates a country record for Bouvet Island (BV).</summary>
    public static Country BouvetIsland => new Country("BV", "BVT", "074", "Bouvet Island");

    /// <summary>Creates a country record for Botswana (BW).</summary>
    public static Country Botswana => new Country("BW", "BWA", "072", "Botswana", officialName: "Republic of Botswana");

    /// <summary>Creates a country record for Belarus (BY).</summary>
    public static Country Belarus => new Country("BY", "BLR", "112", "Belarus");

    /// <summary>Creates a country record for Belize (BZ).</summary>
    public static Country Belize => new Country("BZ", "BLZ", "084", "Belize", officialName: "Belize");

    /// <summary>Creates a country record for Canada (CA).</summary>
    public static Country Canada => new Country("CA", "CAN", "124", "Canada", officialName: "Canada");

    /// <summary>Creates a country record for Cocos (Keeling) Islands (CC).</summary>
    public static Country CocosKeelingIslands => new Country("CC", "CCK", "166", "Cocos (Keeling) Islands", officialName: "Cocos Islands");

    /// <summary>Creates a country record for Democratic Republic of the Congo (CD).</summary>
    public static Country DemocraticRepublicOfTheCongo => new Country("CD", "COD", "180", "Democratic Republic of the Congo");

    /// <summary>Creates a country record for Central African Republic (CF).</summary>
    public static Country CentralAfricanRepublic => new Country("CF", "CAF", "140", "Central African Republic", officialName: "Central African Republic");

    /// <summary>Creates a country record for Republic of the Congo (CG).</summary>
    public static Country RepublicOfTheCongo => new Country("CG", "COG", "178", "Republic of the Congo", officialName: "Republic of the Congo");

    /// <summary>Creates a country record for Switzerland (CH).</summary>
    public static Country Switzerland => new Country("CH", "CHE", "756", "Switzerland", officialName: "Swiss Confederation");

    /// <summary>Creates a country record for Ivory Coast (CI).</summary>
    public static Country IvoryCoast => new Country("CI", "CIV", "384", "Ivory Coast", officialName: "Republic of Côte d’Ivoire");

    /// <summary>Creates a country record for Cook Islands (CK).</summary>
    public static Country CookIslands => new Country("CK", "COK", "184", "Cook Islands", officialName: "Cook Islands");

    /// <summary>Creates a country record for Chile (CL).</summary>
    public static Country Chile => new Country("CL", "CHL", "152", "Chile", officialName: "Republic of Chile");

    /// <summary>Creates a country record for Cameroon (CM).</summary>
    public static Country Cameroon => new Country("CM", "CMR", "120", "Cameroon", officialName: "Republic of Cameroon");

    /// <summary>Creates a country record for China (CN).</summary>
    public static Country China => new Country("CN", "CHN", "156", "China");

    /// <summary>Creates a country record for Colombia (CO).</summary>
    public static Country Colombia => new Country("CO", "COL", "170", "Colombia", officialName: "Republic of Colombia");

    /// <summary>Creates a country record for Costa Rica (CR).</summary>
    public static Country CostaRica => new Country("CR", "CRI", "188", "Costa Rica", officialName: "Republic of Costa Rica");

    /// <summary>Creates a country record for Cuba (CU).</summary>
    public static Country Cuba => new Country("CU", "CUB", "192", "Cuba", officialName: "Republic of Cuba");

    /// <summary>Creates a country record for Cape Verde (CV).</summary>
    public static Country CapeVerde => new Country("CV", "CPV", "132", "Cape Verde");

    /// <summary>Creates a country record for Curaçao (CW).</summary>
    public static Country Curacao => new Country("CW", "CUW", "531", "Curaçao", officialName: "Curaçao");

    /// <summary>Creates a country record for Christmas Island (CX).</summary>
    public static Country ChristmasIsland => new Country("CX", "CXR", "162", "Christmas Island");

    /// <summary>Creates a country record for Cyprus (CY).</summary>
    public static Country Cyprus => new Country("CY", "CYP", "196", "Cyprus", officialName: "Republic of Cyprus");

    /// <summary>Creates a country record for Czech Republic (CZ).</summary>
    public static Country CzechRepublic => new Country("CZ", "CZE", "203", "Czech Republic", officialName: "Czech Republic");

    /// <summary>Creates a country record for Germany (DE).</summary>
    public static Country Germany => new Country("DE", "DEU", "276", "Germany");

    /// <summary>Creates a country record for Djibouti (DJ).</summary>
    public static Country Djibouti => new Country("DJ", "DJI", "262", "Djibouti");

    /// <summary>Creates a country record for Denmark (DK).</summary>
    public static Country Denmark => new Country("DK", "DNK", "208", "Denmark");

    /// <summary>Creates a country record for Dominica (DM).</summary>
    public static Country Dominica => new Country("DM", "DMA", "212", "Dominica");

    /// <summary>Creates a country record for Dominican Republic (DO).</summary>
    public static Country DominicanRepublic => new Country("DO", "DOM", "214", "Dominican Republic");

    /// <summary>Creates a country record for Algeria (DZ).</summary>
    public static Country Algeria => new Country("DZ", "DZA", "012", "Algeria");

    /// <summary>Creates a country record for Ecuador (EC).</summary>
    public static Country Ecuador => new Country("EC", "ECU", "218", "Ecuador");

    /// <summary>Creates a country record for Estonia (EE).</summary>
    public static Country Estonia => new Country("EE", "EST", "233", "Estonia");

    /// <summary>Creates a country record for Egypt (EG).</summary>
    public static Country Egypt => new Country("EG", "EGY", "818", "Egypt");

    /// <summary>Creates a country record for Western Sahara (EH).</summary>
    public static Country WesternSahara => new Country("EH", "ESH", "732", "Western Sahara", officialName: "Western Sahara");

    /// <summary>Creates a country record for Eritrea (ER).</summary>
    public static Country Eritrea => new Country("ER", "ERI", "232", "Eritrea");

    /// <summary>Creates a country record for Spain (ES).</summary>
    public static Country Spain => new Country("ES", "ESP", "724", "Spain");

    /// <summary>Creates a country record for Ethiopia (ET).</summary>
    public static Country Ethiopia => new Country("ET", "ETH", "231", "Ethiopia");

    /// <summary>Creates a country record for Finland (FI).</summary>
    public static Country Finland => new Country("FI", "FIN", "246", "Finland");

    /// <summary>Creates a country record for Fiji (FJ).</summary>
    public static Country Fiji => new Country("FJ", "FJI", "242", "Fiji");

    /// <summary>Creates a country record for Falkland Islands (FK).</summary>
    public static Country FalklandIslands => new Country("FK", "FLK", "238", "Falkland Islands");

    /// <summary>Creates a country record for Federated States of Micronesia (FM).</summary>
    public static Country FederatedStatesOfMicronesia => new Country("FM", "FSM", "583", "Federated States of Micronesia");

    /// <summary>Creates a country record for Faroe Islands (FO).</summary>
    public static Country FaroeIslands => new Country("FO", "FRO", "234", "Faroe Islands");

    /// <summary>Creates a country record for France (FR).</summary>
    public static Country France => new Country("FR", "FRA", "250", "France");

    /// <summary>Creates a country record for Gabon (GA).</summary>
    public static Country Gabon => new Country("GA", "GAB", "266", "Gabon");

    /// <summary>Creates a country record for United Kingdom (GB).</summary>
    public static Country UnitedKingdom => new Country("GB", "GBR", "826", "United Kingdom", officialName: "United Kingdom of Great Britain and Northern Ireland");

    /// <summary>Creates a country record for Grenada (GD).</summary>
    public static Country Grenada => new Country("GD", "GRD", "308", "Grenada", officialName: "Grenada");

    /// <summary>Creates a country record for Georgia (GE).</summary>
    public static Country Georgia => new Country("GE", "GEO", "268", "Georgia", officialName: "Georgia");

    /// <summary>Creates a country record for French Guiana (GF).</summary>
    public static Country FrenchGuiana => new Country("GF", "GUF", "254", "French Guiana");

    /// <summary>Creates a country record for Guernsey (GG).</summary>
    public static Country Guernsey => new Country("GG", "GGY", "831", "Guernsey", officialName: "Bailiwick of Guernsey");

    /// <summary>Creates a country record for Ghana (GH).</summary>
    public static Country Ghana => new Country("GH", "GHA", "288", "Ghana", officialName: "Ghana");

    /// <summary>Creates a country record for Gibraltar (GI).</summary>
    public static Country Gibraltar => new Country("GI", "GIB", "292", "Gibraltar", officialName: "Gibraltar");

    /// <summary>Creates a country record for Greenland (GL).</summary>
    public static Country Greenland => new Country("GL", "GRL", "304", "Greenland");

    /// <summary>Creates a country record for Gambia (GM).</summary>
    public static Country Gambia => new Country("GM", "GMB", "270", "Gambia", officialName: "Republic of The Gambia");

    /// <summary>Creates a country record for Guinea (GN).</summary>
    public static Country Guinea => new Country("GN", "GIN", "324", "Guinea");

    /// <summary>Creates a country record for Guadeloupe (GP).</summary>
    public static Country Guadeloupe => new Country("GP", "GLP", "312", "Guadeloupe");

    /// <summary>Creates a country record for Equatorial Guinea (GQ).</summary>
    public static Country EquatorialGuinea => new Country("GQ", "GNQ", "226", "Equatorial Guinea");

    /// <summary>Creates a country record for Greece (GR).</summary>
    public static Country Greece => new Country("GR", "GRC", "300", "Greece", officialName: "Hellenic Republic");

    /// <summary>Creates a country record for South Georgia and the South Sandwich Islands (GS).</summary>
    public static Country SouthGeorgiaAndTheSouthSandwichIslands => new Country("GS", "SGS", "239", "South Georgia and the South Sandwich Islands", officialName: "South Georgia and the South Sandwich Islands");

    /// <summary>Creates a country record for Guatemala (GT).</summary>
    public static Country Guatemala => new Country("GT", "GTM", "320", "Guatemala");

    /// <summary>Creates a country record for Guam (GU).</summary>
    public static Country Guam => new Country("GU", "GUM", "316", "Guam", officialName: "Guam");

    /// <summary>Creates a country record for Guinea-Bissau (GW).</summary>
    public static Country GuineaBissau => new Country("GW", "GNB", "624", "Guinea-Bissau");

    /// <summary>Creates a country record for Guyana (GY).</summary>
    public static Country Guyana => new Country("GY", "GUY", "328", "Guyana");

    /// <summary>Creates a country record for Hong Kong (HK).</summary>
    public static Country HongKong => new Country("HK", "HKG", "344", "Hong Kong");

    /// <summary>Creates a country record for Heard Island and McDonald Islands (HM).</summary>
    public static Country HeardIslandAndMcDonaldIslands => new Country("HM", "HMD", "334", "Heard Island and McDonald Islands");

    /// <summary>Creates a country record for Honduras (HN).</summary>
    public static Country Honduras => new Country("HN", "HND", "340", "Honduras");

    /// <summary>Creates a country record for Croatia (HR).</summary>
    public static Country Croatia => new Country("HR", "HRV", "191", "Croatia");

    /// <summary>Creates a country record for Haiti (HT).</summary>
    public static Country Haiti => new Country("HT", "HTI", "332", "Haiti");

    /// <summary>Creates a country record for Hungary (HU).</summary>
    public static Country Hungary => new Country("HU", "HUN", "348", "Hungary");

    /// <summary>Creates a country record for Indonesia (ID).</summary>
    public static Country Indonesia => new Country("ID", "IDN", "360", "Indonesia");

    /// <summary>Creates a country record for Ireland (IE).</summary>
    public static Country Ireland => new Country("IE", "IRL", "372", "Ireland", officialName: "Ireland");

    /// <summary>Creates a country record for Israel (IL).</summary>
    public static Country Israel => new Country("IL", "ISR", "376", "Israel");

    /// <summary>Creates a country record for Isle of Man (IM).</summary>
    public static Country IsleOfMan => new Country("IM", "IMN", "833", "Isle of Man", officialName: "Isle of Man");

    /// <summary>Creates a country record for India (IN).</summary>
    public static Country India => new Country("IN", "IND", "356", "India", officialName: "Republic of India");

    /// <summary>Creates a country record for British Indian Ocean Territory (IO).</summary>
    public static Country BritishIndianOceanTerritory => new Country("IO", "IOT", "086", "British Indian Ocean Territory", officialName: "British Indian Ocean Territory");

    /// <summary>Creates a country record for Iraq (IQ).</summary>
    public static Country Iraq => new Country("IQ", "IRQ", "368", "Iraq", officialName: "Republic of Iraq");

    /// <summary>Creates a country record for Iran (IR).</summary>
    public static Country Iran => new Country("IR", "IRN", "364", "Iran");

    /// <summary>Creates a country record for Iceland (IS).</summary>
    public static Country Iceland => new Country("IS", "ISL", "352", "Iceland");

    /// <summary>Creates a country record for Italy (IT).</summary>
    public static Country Italy => new Country("IT", "ITA", "380", "Italy");

    /// <summary>Creates a country record for Jersey (JE).</summary>
    public static Country Jersey => new Country("JE", "JEY", "832", "Jersey", officialName: "Jersey");

    /// <summary>Creates a country record for Jamaica (JM).</summary>
    public static Country Jamaica => new Country("JM", "JAM", "388", "Jamaica", officialName: "Jamaica");

    /// <summary>Creates a country record for Jordan (JO).</summary>
    public static Country Jordan => new Country("JO", "JOR", "400", "Jordan");

    /// <summary>Creates a country record for Japan (JP).</summary>
    public static Country Japan => new Country("JP", "JPN", "392", "Japan");

    /// <summary>Creates a country record for Kenya (KE).</summary>
    public static Country Kenya => new Country("KE", "KEN", "404", "Kenya", officialName: "Republic of Kenya");

    /// <summary>Creates a country record for Kyrgyzstan (KG).</summary>
    public static Country Kyrgyzstan => new Country("KG", "KGZ", "417", "Kyrgyzstan");

    /// <summary>Creates a country record for Cambodia (KH).</summary>
    public static Country Cambodia => new Country("KH", "KHM", "116", "Cambodia", officialName: "Kingdom of Cambodia");

    /// <summary>Creates a country record for Kiribati (KI).</summary>
    public static Country Kiribati => new Country("KI", "KIR", "296", "Kiribati", officialName: "Republic of Kiribati");

    /// <summary>Creates a country record for Comoros (KM).</summary>
    public static Country Comoros => new Country("KM", "COM", "174", "Comoros", officialName: "Union of the Comoros");

    /// <summary>Creates a country record for Saint Kitts and Nevis (KN).</summary>
    public static Country SaintKittsAndNevis => new Country("KN", "KNA", "659", "Saint Kitts and Nevis", officialName: "Saint Kitts and Nevis");

    /// <summary>Creates a country record for North Korea (KP).</summary>
    public static Country NorthKorea => new Country("KP", "PRK", "408", "North Korea");

    /// <summary>Creates a country record for South Korea (KR).</summary>
    public static Country SouthKorea => new Country("KR", "KOR", "410", "South Korea", officialName: "Republic of Korea");

    /// <summary>Creates a country record for Kuwait (KW).</summary>
    public static Country Kuwait => new Country("KW", "KWT", "414", "Kuwait");

    /// <summary>Creates a country record for Cayman Islands (KY).</summary>
    public static Country CaymanIslands => new Country("KY", "CYM", "136", "Cayman Islands", officialName: "Cayman Islands");

    /// <summary>Creates a country record for Kazakhstan (KZ).</summary>
    public static Country Kazakhstan => new Country("KZ", "KAZ", "398", "Kazakhstan");

    /// <summary>Creates a country record for Laos (LA).</summary>
    public static Country Laos => new Country("LA", "LAO", "418", "Laos");

    /// <summary>Creates a country record for Lebanon (LB).</summary>
    public static Country Lebanon => new Country("LB", "LBN", "422", "Lebanon");

    /// <summary>Creates a country record for Saint Lucia (LC).</summary>
    public static Country SaintLucia => new Country("LC", "LCA", "662", "Saint Lucia", officialName: "Saint Lucia");

    /// <summary>Creates a country record for Liechtenstein (LI).</summary>
    public static Country Liechtenstein => new Country("LI", "LIE", "438", "Liechtenstein");

    /// <summary>Creates a country record for Sri Lanka (LK).</summary>
    public static Country SriLanka => new Country("LK", "LKA", "144", "Sri Lanka");

    /// <summary>Creates a country record for Liberia (LR).</summary>
    public static Country Liberia => new Country("LR", "LBR", "430", "Liberia", officialName: "Liberia");

    /// <summary>Creates a country record for Lesotho (LS).</summary>
    public static Country Lesotho => new Country("LS", "LSO", "426", "Lesotho");

    /// <summary>Creates a country record for Lithuania (LT).</summary>
    public static Country Lithuania => new Country("LT", "LTU", "440", "Lithuania");

    /// <summary>Creates a country record for Luxembourg (LU).</summary>
    public static Country Luxembourg => new Country("LU", "LUX", "442", "Luxembourg", officialName: "Grand Duchy of Luxembourg");

    /// <summary>Creates a country record for Latvia (LV).</summary>
    public static Country Latvia => new Country("LV", "LVA", "428", "Latvia");

    /// <summary>Creates a country record for Libya (LY).</summary>
    public static Country Libya => new Country("LY", "LBY", "434", "Libya", officialName: "State of Libya");

    /// <summary>Creates a country record for Morocco (MA).</summary>
    public static Country Morocco => new Country("MA", "MAR", "504", "Morocco");

    /// <summary>Creates a country record for Monaco (MC).</summary>
    public static Country Monaco => new Country("MC", "MCO", "492", "Monaco");

    /// <summary>Creates a country record for Moldova (MD).</summary>
    public static Country Moldova => new Country("MD", "MDA", "498", "Moldova");

    /// <summary>Creates a country record for Montenegro (ME).</summary>
    public static Country Montenegro => new Country("ME", "MNE", "499", "Montenegro");

    /// <summary>Creates a country record for Saint-Martin (MF).</summary>
    public static Country SaintMartin => new Country("MF", "MAF", "663", "Saint-Martin");

    /// <summary>Creates a country record for Madagascar (MG).</summary>
    public static Country Madagascar => new Country("MG", "MDG", "450", "Madagascar");

    /// <summary>Creates a country record for Marshall Islands (MH).</summary>
    public static Country MarshallIslands => new Country("MH", "MHL", "584", "Marshall Islands", officialName: "Marshall Islands");

    /// <summary>Creates a country record for North Macedonia (MK).</summary>
    public static Country NorthMacedonia => new Country("MK", "MKD", "807", "North Macedonia");

    /// <summary>Creates a country record for Mali (ML).</summary>
    public static Country Mali => new Country("ML", "MLI", "466", "Mali");

    /// <summary>Creates a country record for Myanmar (MM).</summary>
    public static Country Myanmar => new Country("MM", "MMR", "104", "Myanmar");

    /// <summary>Creates a country record for Mongolia (MN).</summary>
    public static Country Mongolia => new Country("MN", "MNG", "496", "Mongolia", officialName: "Mongolia");

    /// <summary>Creates a country record for Macau (MO).</summary>
    public static Country Macau => new Country("MO", "MAC", "446", "Macau");

    /// <summary>Creates a country record for Northern Mariana Islands (MP).</summary>
    public static Country NorthernMarianaIslands => new Country("MP", "MNP", "580", "Northern Mariana Islands", officialName: "Commonwealth of the Northern Mariana Islands");

    /// <summary>Creates a country record for Martinique (MQ).</summary>
    public static Country Martinique => new Country("MQ", "MTQ", "474", "Martinique");

    /// <summary>Creates a country record for Mauritania (MR).</summary>
    public static Country Mauritania => new Country("MR", "MRT", "478", "Mauritania");

    /// <summary>Creates a country record for Montserrat (MS).</summary>
    public static Country Montserrat => new Country("MS", "MSR", "500", "Montserrat", officialName: "Montserrat");

    /// <summary>Creates a country record for Malta (MT).</summary>
    public static Country Malta => new Country("MT", "MLT", "470", "Malta");

    /// <summary>Creates a country record for Mauritius (MU).</summary>
    public static Country Mauritius => new Country("MU", "MUS", "480", "Mauritius", officialName: "Mauritius");

    /// <summary>Creates a country record for Maldives (MV).</summary>
    public static Country Maldives => new Country("MV", "MDV", "462", "Maldives");

    /// <summary>Creates a country record for Malawi (MW).</summary>
    public static Country Malawi => new Country("MW", "MWI", "454", "Malawi", officialName: "Malawi");

    /// <summary>Creates a country record for Mexico (MX).</summary>
    public static Country Mexico => new Country("MX", "MEX", "484", "Mexico", officialName: "United Mexican States");

    /// <summary>Creates a country record for Malaysia (MY).</summary>
    public static Country Malaysia => new Country("MY", "MYS", "458", "Malaysia");

    /// <summary>Creates a country record for Mozambique (MZ).</summary>
    public static Country Mozambique => new Country("MZ", "MOZ", "508", "Mozambique");

    /// <summary>Creates a country record for Namibia (NA).</summary>
    public static Country Namibia => new Country("NA", "NAM", "516", "Namibia", officialName: "Namibia");

    /// <summary>Creates a country record for New Caledonia (NC).</summary>
    public static Country NewCaledonia => new Country("NC", "NCL", "540", "New Caledonia");

    /// <summary>Creates a country record for Niger (NE).</summary>
    public static Country Niger => new Country("NE", "NER", "562", "Niger");

    /// <summary>Creates a country record for Norfolk Island (NF).</summary>
    public static Country NorfolkIsland => new Country("NF", "NFK", "574", "Norfolk Island", officialName: "Territory of Norfolk Island");

    /// <summary>Creates a country record for Nigeria (NG).</summary>
    public static Country Nigeria => new Country("NG", "NGA", "566", "Nigeria");

    /// <summary>Creates a country record for Nicaragua (NI).</summary>
    public static Country Nicaragua => new Country("NI", "NIC", "558", "Nicaragua");

    /// <summary>Creates a country record for Netherlands (NL).</summary>
    public static Country Netherlands => new Country("NL", "NLD", "528", "Netherlands");

    /// <summary>Creates a country record for Norway (NO).</summary>
    public static Country Norway => new Country("NO", "NOR", "578", "Norway");

    /// <summary>Creates a country record for Nepal (NP).</summary>
    public static Country Nepal => new Country("NP", "NPL", "524", "Nepal");

    /// <summary>Creates a country record for Nauru (NR).</summary>
    public static Country Nauru => new Country("NR", "NRU", "520", "Nauru", officialName: "Republic of Naoero");

    /// <summary>Creates a country record for Niue (NU).</summary>
    public static Country Niue => new Country("NU", "NIU", "570", "Niue", officialName: "Niue");

    /// <summary>Creates a country record for New Zealand (NZ).</summary>
    public static Country NewZealand => new Country("NZ", "NZL", "554", "New Zealand", officialName: "New Zealand");

    /// <summary>Creates a country record for Oman (OM).</summary>
    public static Country Oman => new Country("OM", "OMN", "512", "Oman");

    /// <summary>Creates a country record for Panama (PA).</summary>
    public static Country Panama => new Country("PA", "PAN", "591", "Panama");

    /// <summary>Creates a country record for Peru (PE).</summary>
    public static Country Peru => new Country("PE", "PER", "604", "Peru");

    /// <summary>Creates a country record for French Polynesia (PF).</summary>
    public static Country FrenchPolynesia => new Country("PF", "PYF", "258", "French Polynesia");

    /// <summary>Creates a country record for Papua New Guinea (PG).</summary>
    public static Country PapuaNewGuinea => new Country("PG", "PNG", "598", "Papua New Guinea", officialName: "Papua New Guinea");

    /// <summary>Creates a country record for Philippines (PH).</summary>
    public static Country Philippines => new Country("PH", "PHL", "608", "Philippines", officialName: "Republic of the Philippines");

    /// <summary>Creates a country record for Pakistan (PK).</summary>
    public static Country Pakistan => new Country("PK", "PAK", "586", "Pakistan");

    /// <summary>Creates a country record for Poland (PL).</summary>
    public static Country Poland => new Country("PL", "POL", "616", "Poland");

    /// <summary>Creates a country record for Saint Pierre and Miquelon (PM).</summary>
    public static Country SaintPierreAndMiquelon => new Country("PM", "SPM", "666", "Saint Pierre and Miquelon");

    /// <summary>Creates a country record for Pitcairn Islands (PN).</summary>
    public static Country PitcairnIslands => new Country("PN", "PCN", "612", "Pitcairn Islands", officialName: "Pitcairn");

    /// <summary>Creates a country record for Puerto Rico (PR).</summary>
    public static Country PuertoRico => new Country("PR", "PRI", "630", "Puerto Rico", officialName: "Commonwealth of Puerto Rico");

    /// <summary>Creates a country record for Palestine (PS).</summary>
    public static Country Palestine => new Country("PS", "PSE", "275", "Palestine");

    /// <summary>Creates a country record for Portugal (PT).</summary>
    public static Country Portugal => new Country("PT", "PRT", "620", "Portugal");

    /// <summary>Creates a country record for Palau (PW).</summary>
    public static Country Palau => new Country("PW", "PLW", "585", "Palau", officialName: "Palau");

    /// <summary>Creates a country record for Paraguay (PY).</summary>
    public static Country Paraguay => new Country("PY", "PRY", "600", "Paraguay");

    /// <summary>Creates a country record for Qatar (QA).</summary>
    public static Country Qatar => new Country("QA", "QAT", "634", "Qatar");

    /// <summary>Creates a country record for Réunion (RE).</summary>
    public static Country Reunion => new Country("RE", "REU", "638", "Réunion");

    /// <summary>Creates a country record for Romania (RO).</summary>
    public static Country Romania => new Country("RO", "ROU", "642", "Romania");

    /// <summary>Creates a country record for Serbia (RS).</summary>
    public static Country Serbia => new Country("RS", "SRB", "688", "Serbia");

    /// <summary>Creates a country record for Russia (RU).</summary>
    public static Country Russia => new Country("RU", "RUS", "643", "Russia");

    /// <summary>Creates a country record for Rwanda (RW).</summary>
    public static Country Rwanda => new Country("RW", "RWA", "646", "Rwanda", officialName: "Republic of Rwanda");

    /// <summary>Creates a country record for Saudi Arabia (SA).</summary>
    public static Country SaudiArabia => new Country("SA", "SAU", "682", "Saudi Arabia");

    /// <summary>Creates a country record for Solomon Islands (SB).</summary>
    public static Country SolomonIslands => new Country("SB", "SLB", "090", "Solomon Islands", officialName: "Solomon Islands");

    /// <summary>Creates a country record for Seychelles (SC).</summary>
    public static Country Seychelles => new Country("SC", "SYC", "690", "Seychelles", officialName: "Seychelles");

    /// <summary>Creates a country record for Sudan (SD).</summary>
    public static Country Sudan => new Country("SD", "SDN", "729", "Sudan", officialName: "Sudan");

    /// <summary>Creates a country record for Sweden (SE).</summary>
    public static Country Sweden => new Country("SE", "SWE", "752", "Sweden");

    /// <summary>Creates a country record for Singapore (SG).</summary>
    public static Country Singapore => new Country("SG", "SGP", "702", "Singapore", officialName: "Republic of Singapore");

    /// <summary>Creates a country record for Saint Helena, Ascension and Tristan da Cunha (SH).</summary>
    public static Country SaintHelenaAscensionAndTristanDaCunha => new Country("SH", "SHN", "654", "Saint Helena, Ascension and Tristan da Cunha", officialName: "St Helena, Ascension & Tristan da Cunha");

    /// <summary>Creates a country record for Slovenia (SI).</summary>
    public static Country Slovenia => new Country("SI", "SVN", "705", "Slovenia");

    /// <summary>Creates a country record for Svalbard and Jan Mayen (SJ).</summary>
    public static Country SvalbardAndJanMayen => new Country("SJ", "SJM", "744", "Svalbard and Jan Mayen");

    /// <summary>Creates a country record for Slovakia (SK).</summary>
    public static Country Slovakia => new Country("SK", "SVK", "703", "Slovakia");

    /// <summary>Creates a country record for Sierra Leone (SL).</summary>
    public static Country SierraLeone => new Country("SL", "SLE", "694", "Sierra Leone", officialName: "Sierra Leone");

    /// <summary>Creates a country record for San Marino (SM).</summary>
    public static Country SanMarino => new Country("SM", "SMR", "674", "San Marino");

    /// <summary>Creates a country record for Senegal (SN).</summary>
    public static Country Senegal => new Country("SN", "SEN", "686", "Senegal");

    /// <summary>Creates a country record for Somalia (SO).</summary>
    public static Country Somalia => new Country("SO", "SOM", "706", "Somalia", officialName: "Federal Republic of Somalia");

    /// <summary>Creates a country record for Suriname (SR).</summary>
    public static Country Suriname => new Country("SR", "SUR", "740", "Suriname");

    /// <summary>Creates a country record for South Sudan (SS).</summary>
    public static Country SouthSudan => new Country("SS", "SSD", "728", "South Sudan");

    /// <summary>Creates a country record for São Tomé and Príncipe (ST).</summary>
    public static Country SaoTomeAndPrincipe => new Country("ST", "STP", "678", "São Tomé and Príncipe");

    /// <summary>Creates a country record for El Salvador (SV).</summary>
    public static Country ElSalvador => new Country("SV", "SLV", "222", "El Salvador");

    /// <summary>Creates a country record for Sint Maarten (SX).</summary>
    public static Country SintMaarten => new Country("SX", "SXM", "534", "Sint Maarten", officialName: "Sint Maarten");

    /// <summary>Creates a country record for Syria (SY).</summary>
    public static Country Syria => new Country("SY", "SYR", "760", "Syria");

    /// <summary>Creates a country record for Eswatini (SZ).</summary>
    public static Country Eswatini => new Country("SZ", "SWZ", "748", "Eswatini", officialName: "Kingdom of Eswatini");

    /// <summary>Creates a country record for Turks and Caicos Islands (TC).</summary>
    public static Country TurksAndCaicosIslands => new Country("TC", "TCA", "796", "Turks and Caicos Islands", officialName: "Turks and Caicos Islands");

    /// <summary>Creates a country record for Chad (TD).</summary>
    public static Country Chad => new Country("TD", "TCD", "148", "Chad", officialName: "Republic of Chad");

    /// <summary>Creates a country record for French Southern and Antarctic Lands (TF).</summary>
    public static Country FrenchSouthernAndAntarcticLands => new Country("TF", "ATF", "260", "French Southern and Antarctic Lands");

    /// <summary>Creates a country record for Togo (TG).</summary>
    public static Country Togo => new Country("TG", "TGO", "768", "Togo");

    /// <summary>Creates a country record for Thailand (TH).</summary>
    public static Country Thailand => new Country("TH", "THA", "764", "Thailand", officialName: "Kingdom of Thailand");

    /// <summary>Creates a country record for Tajikistan (TJ).</summary>
    public static Country Tajikistan => new Country("TJ", "TJK", "762", "Tajikistan");

    /// <summary>Creates a country record for Tokelau (TK).</summary>
    public static Country Tokelau => new Country("TK", "TKL", "772", "Tokelau", officialName: "Tokelau");

    /// <summary>Creates a country record for Timor-Leste (TL).</summary>
    public static Country TimorLeste => new Country("TL", "TLS", "626", "Timor-Leste");

    /// <summary>Creates a country record for Turkmenistan (TM).</summary>
    public static Country Turkmenistan => new Country("TM", "TKM", "795", "Turkmenistan");

    /// <summary>Creates a country record for Tunisia (TN).</summary>
    public static Country Tunisia => new Country("TN", "TUN", "788", "Tunisia");

    /// <summary>Creates a country record for Tonga (TO).</summary>
    public static Country Tonga => new Country("TO", "TON", "776", "Tonga", officialName: "Tonga");

    /// <summary>Creates a country record for Turkey (TR).</summary>
    public static Country Turkey => new Country("TR", "TUR", "792", "Turkey");

    /// <summary>Creates a country record for Trinidad and Tobago (TT).</summary>
    public static Country TrinidadAndTobago => new Country("TT", "TTO", "780", "Trinidad and Tobago", officialName: "Trinidad and Tobago");

    /// <summary>Creates a country record for Tuvalu (TV).</summary>
    public static Country Tuvalu => new Country("TV", "TUV", "798", "Tuvalu", officialName: "Tuvalu");

    /// <summary>Creates a country record for Taiwan (TW).</summary>
    public static Country Taiwan => new Country("TW", "TWN", "158", "Taiwan");

    /// <summary>Creates a country record for Tanzania (TZ).</summary>
    public static Country Tanzania => new Country("TZ", "TZA", "834", "Tanzania");

    /// <summary>Creates a country record for Ukraine (UA).</summary>
    public static Country Ukraine => new Country("UA", "UKR", "804", "Ukraine");

    /// <summary>Creates a country record for Uganda (UG).</summary>
    public static Country Uganda => new Country("UG", "UGA", "800", "Uganda", officialName: "Uganda");

    /// <summary>Creates a country record for United States Minor Outlying Islands (UM).</summary>
    public static Country UnitedStatesMinorOutlyingIslands => new Country("UM", "UMI", "581", "United States Minor Outlying Islands");

    /// <summary>Creates a country record for United States (US).</summary>
    public static Country UnitedStates => new Country("US", "USA", "840", "United States", officialName: "the United States of America");

    /// <summary>Creates a country record for Uruguay (UY).</summary>
    public static Country Uruguay => new Country("UY", "URY", "858", "Uruguay");

    /// <summary>Creates a country record for Uzbekistan (UZ).</summary>
    public static Country Uzbekistan => new Country("UZ", "UZB", "860", "Uzbekistan");

    /// <summary>Creates a country record for Vatican City (VA).</summary>
    public static Country VaticanCity => new Country("VA", "VAT", "336", "Vatican City");

    /// <summary>Creates a country record for Saint Vincent and the Grenadines (VC).</summary>
    public static Country SaintVincentAndTheGrenadines => new Country("VC", "VCT", "670", "Saint Vincent and the Grenadines", officialName: "Saint Vincent and the Grenadines");

    /// <summary>Creates a country record for Venezuela (VE).</summary>
    public static Country Venezuela => new Country("VE", "VEN", "862", "Venezuela", officialName: "Bolivarian Republic of Venezuela");

    /// <summary>Creates a country record for British Virgin Islands (VG).</summary>
    public static Country BritishVirginIslands => new Country("VG", "VGB", "092", "British Virgin Islands", officialName: "British Virgin Islands");

    /// <summary>Creates a country record for United States Virgin Islands (VI).</summary>
    public static Country UnitedStatesVirginIslands => new Country("VI", "VIR", "850", "United States Virgin Islands", officialName: "U.S. Virgin Islands");

    /// <summary>Creates a country record for Vietnam (VN).</summary>
    public static Country Vietnam => new Country("VN", "VNM", "704", "Vietnam", officialName: "Socialist Republic of Vietnam");

    /// <summary>Creates a country record for Vanuatu (VU).</summary>
    public static Country Vanuatu => new Country("VU", "VUT", "548", "Vanuatu");

    /// <summary>Creates a country record for Wallis and Futuna (WF).</summary>
    public static Country WallisAndFutuna => new Country("WF", "WLF", "876", "Wallis and Futuna");

    /// <summary>Creates a country record for Samoa (WS).</summary>
    public static Country Samoa => new Country("WS", "WSM", "882", "Samoa");

    /// <summary>Creates a country record for Yemen (YE).</summary>
    public static Country Yemen => new Country("YE", "YEM", "887", "Yemen");

    /// <summary>Creates a country record for Mayotte (YT).</summary>
    public static Country Mayotte => new Country("YT", "MYT", "175", "Mayotte");

    /// <summary>Creates a country record for South Africa (ZA).</summary>
    public static Country SouthAfrica => new Country("ZA", "ZAF", "710", "South Africa", officialName: "Republic of South Africa");

    /// <summary>Creates a country record for Zambia (ZM).</summary>
    public static Country Zambia => new Country("ZM", "ZMB", "894", "Zambia", officialName: "Zambia");

    /// <summary>Creates a country record for Zimbabwe (ZW).</summary>
    public static Country Zimbabwe => new Country("ZW", "ZWE", "716", "Zimbabwe");

}
