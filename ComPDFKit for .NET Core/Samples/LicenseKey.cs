using ComPDFKit.NativeMethod;
using System.Xml;
using static ComPDFKit.NativeMethod.CPDFSDKVerifier;

public static class SDKLicenseHelper
{
    public static string ParseLicenseXML()
    {
        try
        {
            XmlDocument xmlDocument = new XmlDocument();
            xmlDocument.Load("license_key_dotnet.xml");
            XmlNode xmlNode = xmlDocument.SelectSingleNode("/license/key");
            if (xmlNode == null)
            {
                return string.Empty;
            }
            else
            {
                return xmlNode.InnerText;
            }
        }
        catch
        {
            return string.Empty;
        }
    }

    public static bool LicenseVerify()
    {
        // LoadNativeLibrary also records this application's assembly name (the license application ID),
        // so call it from the application before LicenseVerify.
        if (!LoadNativeLibrary())
            return false;

        // Passing the XML file path handles both online and offline licenses (<type> in the file).
        string licensePath = System.IO.Path.Combine(System.AppContext.BaseDirectory, "license_key_dotnet.xml");
        if (!System.IO.File.Exists(licensePath))
            licensePath = "license_key_dotnet.xml";
        LicenseErrorCode verifyResult = CPDFSDKVerifier.LicenseVerify(licensePath);
        return (verifyResult == LicenseErrorCode.E_LICENSE_SUCCESS);
    }
}
