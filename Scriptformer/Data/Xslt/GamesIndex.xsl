<?xml version="1.0" encoding="UTF-8"?>
<!-- XSLT 2 : fichier XML qui liste TOUTES les parties (nom du joueur, date, score).
     Entrée : Saves/players.xml (la liste des fichiers joueurs). Sortie : Saves/games.xml -->
<xsl:stylesheet version="1.0"
                xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                xmlns:ps="http://www.example.org/players"
                xmlns:pl="http://www.example.org/player"
                exclude-result-prefixes="ps pl">

    <xsl:output method="xml" indent="yes"/>

    <xsl:template match="/">
        <games xmlns="http://www.example.org/games">
            <!-- document() ouvre le fichier de chaque joueur, puis on prend toutes ses parties -->
            <xsl:apply-templates select="document(//ps:player/@file)//pl:game"/>
        </games>
    </xsl:template>

    <!-- Pour chaque partie, on écrit un élément <game> avec seulement 3 attributs -->
    <xsl:template match="pl:game">
        <xsl:element name="game" namespace="http://www.example.org/games">
            <xsl:attribute name="player"><xsl:value-of select="../../@name"/></xsl:attribute>
            <xsl:attribute name="date"><xsl:value-of select="@date"/></xsl:attribute>
            <xsl:attribute name="score"><xsl:value-of select="@score"/></xsl:attribute>
        </xsl:element>
    </xsl:template>

</xsl:stylesheet>
