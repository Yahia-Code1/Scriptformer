
<?xml version="1.0" encoding="UTF-8"?>
<!-- XSLT 3 : page HTML des meilleurs scores.
     Entrée : Saves/games.xml (fabriqué par GamesIndex.xsl) -->
<xsl:stylesheet version="1.0"
                xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                xmlns:gm="http://www.example.org/games">

    <xsl:output method="html"/>

    <xsl:template match="/">
        <html>
            <head>
                <title>Meilleurs scores</title>
                <style>
                    body {background-color: powderblue;}
                    h1   {color: blue;}
                    table, th, td {border: 1px solid white; border-collapse: collapse;}
                    th, td {background-color: #96D4D4; padding: 5px;}
                </style>
            </head>
            <body>
                <h1>Meilleurs scores</h1>
                <h2>Il y a <xsl:value-of select="count(//gm:game)"/> parties</h2>
                <table>
                    <tr><th>Rang</th><th>Joueur</th><th>Score</th><th>Date</th></tr>
                    <!-- on trie les parties : le plus grand score en premier -->
                    <xsl:apply-templates select="//gm:game">
                        <xsl:sort select="@score" data-type="number" order="descending"/>
                    </xsl:apply-templates>
                </table>
            </body>
        </html>
    </xsl:template>

    <!-- Une ligne du tableau pour chaque partie -->
    <xsl:template match="gm:game">
        <tr>
            <td><xsl:value-of select="position()"/></td>
            <td><xsl:value-of select="@player"/></td>
            <td><xsl:value-of select="@score"/></td>
            <td><xsl:value-of select="@date"/></td>
        </tr>
    </xsl:template>

</xsl:stylesheet>
