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

            document.Release();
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

            document2.Release();
            Console.WriteLine("--------------------");
            #endregion

            #region FindAndRedactText
            CPDFDocument document3 = CPDFDocument.InitWithFilePath("Text.pdf");
            if (FindAndRedactText(document3))
            {
                Console.WriteLine("Find and redact text done.");
            }
            else
            {
                Console.WriteLine("Find and redact text failed.");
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
            newDocument.Release();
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
            newDocument.Release();
            
            return true;
        }
        /// <summary>
        /// Find text by a regular expression, mark the matches and an extra area for redaction,
        /// apply the marks, then reopen the saved file and verify that the text is gone.
        /// </summary>
        /// <param name="document">Regular document with some text</param>
        /// <returns></returns>
        static private bool FindAndRedactText(CPDFDocument document)
        {
            // 1. Find: four-digit years such as 1993. Finding does not change the document.
            CPDFRedactSearchOptions options = new CPDFRedactSearchOptions
            {
                Mode = CPDFRedactTextMatchMode.Regex,
                RuleId = "year"
            };
            string pattern = @"\b(19|20)\d{2}\b";
            CPDFRedactSearchResult searchResult = document.FindTextForRedaction(pattern, options);
            if (!searchResult.Success)
            {
                Console.WriteLine("Find failed: " + searchResult.Error);
                document.Release();
                return false;
            }
            Console.WriteLine("Matches found: {0}", searchResult.Matches.Count);

            // 2. Mark: the matches you choose, plus any area of a page.
            CPDFRedactMarkStyle style = new CPDFRedactMarkStyle
            {
                FillColor = new byte[] { 0, 0, 0 },
                OutlineColor = new byte[] { 255, 0, 0 },
                OverlayText = "REDACTED"
            };
            CPDFRedactMarkResult markResult = document.MarkTextForRedaction(searchResult.Matches, style);
            Console.WriteLine("Redaction marks created: {0}", markResult.AnnotationsCreated);

            document.AddRedactionRegion(new CPDFRedactRegion
            {
                PageIndex = 1,
                Rect = new CRect(0, 100, 200, 0),
                Style = style
            });

            // 3. Apply: removes the content under every redaction mark for good.
            CPDFRedactApplyResult applyResult = document.ApplyMarkedRedactions();
            if (!applyResult.Success)
            {
                Console.WriteLine("Apply failed on pages: " + string.Join(",", applyResult.FailedPages));
                document.Release();
                return false;
            }

            string path = Path.Combine(outputPath, "FindAndRedactTest.pdf");
            bool saved = document.WriteToFilePath(path);
            document.Release();
            if (!saved)
            {
                return false;
            }
            Console.WriteLine("Browse the changed file in " + path);

            // 4. Verify: reopen the saved file and search again.
            CPDFDocument savedDocument = CPDFDocument.InitWithFilePath(path);
            CPDFRedactVerificationResult verifyResult = savedDocument.VerifyNoTextForRedaction(pattern, options);
            savedDocument.Release();
            Console.WriteLine("No matching text left: {0}", verifyResult.Clean);
            return verifyResult.Clean;
        }
    }
}
