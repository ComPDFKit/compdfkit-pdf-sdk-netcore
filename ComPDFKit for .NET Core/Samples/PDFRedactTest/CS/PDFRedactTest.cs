using ComPDFKit.Import;
using ComPDFKit.PDFAnnotation;
using ComPDFKit.PDFDocument;
using ComPDFKit.PDFPage;
using System; 
using System.IO; 
using System.Windows;

namespace PDFRedactTest
{
    internal class PDFRedactTest
    {
        private static string outputPath =Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(System.IO.Directory.GetCurrentDirectory()))) ?? string.Empty, "Output", "CS");
        static void Main(string[] args)
        {
            #region Perparation work
            Console.WriteLine("Running redact test sample…\r\n");
            SDKLicenseHelper.LicenseVerify();

            CPDFDocument document = CPDFDocument.InitWithFilePath("CommonFivePage.pdf");
            
            string str = document.PageAtIndex(0).GetTextPage().GetSelectText(new CPoint(300, 240), new CPoint(400, 300), new CPoint(0, 0));
            Console.WriteLine("The text need to be redact is: {0}", str);

            if (!Directory.Exists(outputPath))
            {
                Directory.CreateDirectory(outputPath);
            }
            #endregion

            #region Redact
            if (Redact(document))
            {
                Console.WriteLine("Redact done.");
            }
            else
            {
                Console.WriteLine("Redact failed.");
            }

            Console.WriteLine("--------------------");
            #endregion

            #region ErasureRedact
            CPDFDocument document2 = CPDFDocument.InitWithFilePath("CommonFivePage.pdf");
            
            string str2 = document2.PageAtIndex(0).GetTextPage().GetSelectText(new CPoint(300, 240), new CPoint(400, 300), new CPoint(0, 0));
            Console.WriteLine("The text need to be erasure redacted is: {0}", str2);

            if (ErasureRedact(document2))
            {
                Console.WriteLine("Erasure redaction done.");
            }
            else
            {
                Console.WriteLine("Erasure redaction failed.");
            }

            Console.WriteLine("--------------------");
            #endregion

            Console.WriteLine("Done!");
            Console.WriteLine("--------------------");

            Console.ReadLine();
        }

        /// <summary>
        /// Redact an area in PDF
        /// </summary>
        /// <param name="document">Regular document with some text</param>
        /// <returns></returns>
        static private bool Redact(CPDFDocument document)
        {
            CPDFPage page = document.PageAtIndex(0);
            CPDFRedactAnnotation redact = page.CreateAnnot(C_ANNOTATION_TYPE.C_ANNOTATION_REDACT) as CPDFRedactAnnotation;
            //Set radact rect: cover the title
            redact.SetRect(new CRect(300, 300, 400, 240));
            //Set overlay text: REDACTED
            redact.SetOverlayText("REDACTED");

            //Properties of cover text
            CTextAttribute textAttribute = new CTextAttribute();
            textAttribute.FontName = "Helvetica";
            textAttribute.FontSize = 12;
            byte[] fontColor = { 255, 0, 0 };
            textAttribute.FontColor = fontColor;
            redact.SetTextDa(textAttribute);
            redact.SetTextAlignment(C_TEXT_ALIGNMENT.ALIGNMENT_LEFT);

            //Properties of cover square
            byte[] fillColor = { 255, 0, 0 };
            redact.SetFillColor(fillColor);
            byte[] outlineColor = { 0, 255, 0 };
            redact.SetOutlineColor(outlineColor);

            redact.UpdateAp();
            document.ApplyRedaction();
            // Save to pointed path so you can observe the effect.
            string path = Path.Combine(outputPath, "RedactTest.pdf");
            if (!document.WriteToFilePath(path))
            {
                return false;
            }
            Console.WriteLine("Browse the changed file in " + path);
            CPDFDocument newDocument = CPDFDocument.InitWithFilePath(path);

            //Validation: try to get the text of the covered area
            string str = newDocument.PageAtIndex(0).GetTextPage().GetSelectText(new CPoint(60, 200), new CPoint(560, 250), new CPoint(0, 0));
            Console.WriteLine("Text in the redacted area is: {0}", str); 
            return true;
        }

        /// <summary>
        /// Erasure redact an area in PDF using page-level ApplyRedaction API.
        /// Unlike the Redact sample which uses document.ApplyRedaction(), this method
        /// uses page.ApplyRedaction() to apply redaction at the page level directly,
        /// with no overlay text or color styling — a clean erasure effect.
        /// Note: CPDFPage.ErasureRedaction(CRect) is documented in the SDK XML but not yet
        /// available in the current DLL. This sample uses page.ApplyRedaction() as an
        /// equivalent approach until the API becomes available.
        /// </summary>
        /// <param name="document">Regular document with some text</param>
        /// <returns></returns>
        static private bool ErasureRedact(CPDFDocument document)
        {
            CPDFPage page = document.PageAtIndex(0);
            CPDFRedactAnnotation redact = page.CreateAnnot(C_ANNOTATION_TYPE.C_ANNOTATION_REDACT) as CPDFRedactAnnotation;

            //Erasure redact the same area as the Redact sample
            CRect redactRect = new CRect(300, 300, 400, 240);
            redact.SetRect(redactRect);

            //No overlay text and no fill color — clean erasure (blank area)
            redact.UpdateAp();

            //Apply redaction at page level (page.ApplyRedaction) instead of document level
            if (!page.ApplyRedaction())
            {
                Console.WriteLine("ErasureRedaction operation failed.");
                return false;
            }

            //Save to pointed path so you can observe the effect.
            string path = Path.Combine(outputPath, "ErasureRedactTest.pdf");
            if (!document.WriteToFilePath(path))
            {
                return false;
            }
            Console.WriteLine("Browse the changed file in " + path);
            
            //Validation: try to get the text of the covered area
            CPDFDocument newDocument = CPDFDocument.InitWithFilePath(path);
            string str = newDocument.PageAtIndex(0).GetTextPage().GetSelectText(new CPoint(300, 240), new CPoint(400, 300), new CPoint(0, 0));
            Console.WriteLine("Text in the erasure redacted area is: {0}", str);
            
            return true;
        }
    }
}
